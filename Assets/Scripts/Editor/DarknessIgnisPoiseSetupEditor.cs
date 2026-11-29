#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace InfiniteLabyrinth.Editor
{
  /// <summary>
  /// Công cụ Editor đồng bộ hệ thống Poise + trạng thái choáng Weaken cho Boss Darkness Ignis
  /// và đảm bảo cả 3 prefab Boss khóa debug hotkeys mặc định (Non-Destructive: chỉ chạy khi bấm Menu).
  /// </summary>
  public static class DarknessIgnisPoiseSetupEditor
  {
    private const string AnimatorPath = "Assets/Characters/Boss/IgnisTim/DarkNightAnimator.controller";
    private const string WeakenFrontClipPath = "Assets/Characters/Boss/IgnisDo/animation/Animation/WeakenFrontRI.anim";
    private const string WeakenBackClipPath = "Assets/Characters/Boss/IgnisDo/animation/Animation/WeakenBackRI.anim";

    private const string DarknessPrefabPath = "Assets/Characters/Boss/IgnisTim/Boss_DarknessIgnis.prefab";
    private const string RedPrefabPath = "Assets/Characters/Boss/IgnisDo/Boss_RedIgnis.prefab";
    private const string IceGolemPrefabPath = "Assets/Characters/Boss/IceGolem/Boss_IceGolem.prefab";

    [MenuItem("Infinite Labyrinth/Balance/Setup Darkness Ignis Poise & Boss Prefabs", false, 205)]
    public static void ApplyAll()
    {
      bool animOk = SetupDarknessIgnisAnimator();
      bool prefabsOk = UpdateBossPrefabs();
      AssetDatabase.SaveAssets();
      AssetDatabase.Refresh();
      Debug.Log($"<color=cyan>[DarknessIgnisPoiseSetup]</color> Hoàn tất! Animator={animOk}, BossPrefabs={prefabsOk}");
    }

    private static bool SetupDarknessIgnisAnimator()
    {
      AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimatorPath);
      if (controller == null)
      {
        Debug.LogError($"[DarknessIgnisPoiseSetup] Không tìm thấy AnimatorController tại '{AnimatorPath}'!");
        return false;
      }

      AnimationClip frontClip = LoadClip(WeakenFrontClipPath, "WeakenFrontRI");
      AnimationClip backClip = LoadClip(WeakenBackClipPath, "WeakenBackRI");
      if (frontClip == null || backClip == null)
      {
        Debug.LogError("[DarknessIgnisPoiseSetup] Không tìm thấy clip WeakenFrontRI / WeakenBackRI!");
        return false;
      }

      // 1. Bảo đảm có Trigger parameter "Weaken"
      bool hasWeakenParam = false;
      foreach (var p in controller.parameters)
      {
        if (p.name == "Weaken")
        {
          hasWeakenParam = true;
          break;
        }
      }
      if (!hasWeakenParam)
      {
        controller.AddParameter("Weaken", AnimatorControllerParameterType.Trigger);
      }

      AnimatorStateMachine rootSm = controller.layers[0].stateMachine;

      // 2. Xóa các transition AnyState -> Weaken cũ nếu có để tránh trùng lặp
      var anyTransitions = new List<AnimatorStateTransition>(rootSm.anyStateTransitions);
      foreach (var t in anyTransitions)
      {
        if (t == null) continue;
        bool hasWeakenCond = false;
        foreach (var c in t.conditions)
        {
          if (c.parameter == "Weaken")
          {
            hasWeakenCond = true;
            break;
          }
        }
        if (hasWeakenCond || (t.destinationState != null && (t.destinationState.name == "WeakenFrontDI" || t.destinationState.name == "WeakenBackDI")))
        {
          rootSm.RemoveAnyStateTransition(t);
        }
      }

      // 3. Tìm hoặc tạo state WeakenFrontDI, WeakenBackDI và xác định IdleDI
      AnimatorState frontState = FindOrCreateState(rootSm, "WeakenFrontDI", new Vector3(320f, 360f, 0f));
      AnimatorState backState = FindOrCreateState(rootSm, "WeakenBackDI", new Vector3(580f, 360f, 0f));
      AnimatorState idleState = FindState(rootSm, "IdleDI");
      if (idleState == null)
      {
        idleState = rootSm.defaultState;
      }

      frontState.motion = frontClip;
      frontState.speed = 1f;
      frontState.writeDefaultValues = true;

      backState.motion = backClip;
      backState.speed = 1f;
      backState.writeDefaultValues = true;

      // Làm sạch transitions trên 2 state Weaken để cấu hình chuẩn 1:1 với Ignis_animator
      ClearTransitions(frontState);
      ClearTransitions(backState);

      // AnyState -> WeakenFrontDI (khi Trigger Weaken)
      AnimatorStateTransition anyToFront = rootSm.AddAnyStateTransition(frontState);
      anyToFront.hasExitTime = false;
      anyToFront.hasFixedDuration = true;
      anyToFront.duration = 0.08f;
      anyToFront.offset = 0f;
      anyToFront.canTransitionToSelf = false;
      anyToFront.AddCondition(AnimatorConditionMode.If, 0f, "Weaken");

      // WeakenFrontDI -> WeakenBackDI
      AnimatorStateTransition frontToBack = frontState.AddTransition(backState);
      frontToBack.hasExitTime = true;
      frontToBack.exitTime = 0.96f;
      frontToBack.hasFixedDuration = true;
      frontToBack.duration = 0.15f;
      frontToBack.offset = 0f;

      // WeakenBackDI -> IdleDI
      if (idleState != null)
      {
        AnimatorStateTransition backToIdle = backState.AddTransition(idleState);
        backToIdle.hasExitTime = true;
        backToIdle.exitTime = 0.95f;
        backToIdle.hasFixedDuration = true;
        backToIdle.duration = 0.20f;
        backToIdle.offset = 0f;
      }

      EditorUtility.SetDirty(controller);
      return true;
    }

    private static bool UpdateBossPrefabs()
    {
      bool ok = true;

      // 1. Boss_DarknessIgnis.prefab: Poise 500 + Weaken durations + enableDebugHotkeys = false
      GameObject diRoot = PrefabUtility.LoadPrefabContents(DarknessPrefabPath);
      if (diRoot != null)
      {
        var di = diRoot.GetComponent<DarknessIgnisController>();
        if (di != null)
        {
          SerializedObject so = new SerializedObject(di);
          SetFloatProp(so, "maxPoise", 500f);
          SetFloatProp(so, "currentPoise", 500f);
          SetFloatProp(so, "weakenFrontDuration", 4.27f);
          SetFloatProp(so, "weakenBackDuration", 3.63f);
          SetBoolProp(so, "enableDebugHotkeys", false);
          so.ApplyModifiedPropertiesWithoutUndo();
        }
        PrefabUtility.SaveAsPrefabAsset(diRoot, DarknessPrefabPath);
        PrefabUtility.UnloadPrefabContents(diRoot);
      }
      else
      {
        ok = false;
      }

      // 2. Boss_RedIgnis.prefab: bảo đảm enableDebugHotkeys = false
      GameObject riRoot = PrefabUtility.LoadPrefabContents(RedPrefabPath);
      if (riRoot != null)
      {
        var ri = riRoot.GetComponent<RedIgnisController>();
        if (ri != null)
        {
          SerializedObject so = new SerializedObject(ri);
          SetBoolProp(so, "enableDebugHotkeys", false);
          so.ApplyModifiedPropertiesWithoutUndo();
        }
        PrefabUtility.SaveAsPrefabAsset(riRoot, RedPrefabPath);
        PrefabUtility.UnloadPrefabContents(riRoot);
      }

      // 3. Boss_IceGolem.prefab: bảo đảm enableDebugHotkeys = false
      GameObject igRoot = PrefabUtility.LoadPrefabContents(IceGolemPrefabPath);
      if (igRoot != null)
      {
        var ig = igRoot.GetComponent<IceGolemController>();
        if (ig != null)
        {
          SerializedObject so = new SerializedObject(ig);
          SetBoolProp(so, "enableDebugHotkeys", false);
          so.ApplyModifiedPropertiesWithoutUndo();
        }
        PrefabUtility.SaveAsPrefabAsset(igRoot, IceGolemPrefabPath);
        PrefabUtility.UnloadPrefabContents(igRoot);
      }

      return ok;
    }

    private static AnimationClip LoadClip(string directPath, string fallbackName)
    {
      AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(directPath);
      if (clip != null) return clip;

      string[] guids = AssetDatabase.FindAssets($"{fallbackName} t:AnimationClip");
      foreach (string guid in guids)
      {
        string path = AssetDatabase.GUIDToAssetPath(guid);
        AnimationClip found = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (found != null) return found;
      }
      return null;
    }

    private static AnimatorState FindState(AnimatorStateMachine sm, string stateName)
    {
      foreach (var child in sm.states)
      {
        if (child.state != null && child.state.name == stateName)
        {
          return child.state;
        }
      }
      return null;
    }

    private static AnimatorState FindOrCreateState(AnimatorStateMachine sm, string stateName, Vector3 pos)
    {
      AnimatorState existing = FindState(sm, stateName);
      if (existing != null) return existing;
      return sm.AddState(stateName, pos);
    }

    private static void ClearTransitions(AnimatorState state)
    {
      var list = new List<AnimatorStateTransition>(state.transitions);
      foreach (var t in list)
      {
        state.RemoveTransition(t);
      }
    }

    private static void SetFloatProp(SerializedObject so, string propName, float value)
    {
      SerializedProperty p = so.FindProperty(propName);
      if (p != null) p.floatValue = value;
    }

    private static void SetBoolProp(SerializedObject so, string propName, bool value)
    {
      SerializedProperty p = so.FindProperty(propName);
      if (p != null) p.boolValue = value;
    }
  }
}
#endif
