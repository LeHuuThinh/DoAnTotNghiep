import re

def update_prefab(filepath):
    with open(filepath, 'r', encoding='utf-8') as f:
        text = f.read()

    go_names = {}
    for m in re.finditer(r'--- !u!1 &(\d+)\nGameObject:\s+m_ObjectHideFlags: \d+\s+m_CorrespondingSourceObject: [^\n]+\s+m_PrefabInstance: [^\n]+\s+m_PrefabAsset: [^\n]+\s+serializedVersion: \d+\s+m_Component:[^\n]*\n(?:  - component: [^\n]*\n)*\s+m_Layer: \d+\s+m_Name: ([^\n]+)', text):
        go_names[m.group(1)] = m.group(2)

    configs = {
        'Blade_Dark_Tendrils': {
            'speed_max': 0.05,
            'speed_min': 0.02,
            'vel_x_max': 0.03,
            'vel_x_min': -0.03,
            'vel_y_max': 0.28,
            'vel_y_min': 0.14,
            'vel_z_max': 0.14,
            'vel_z_min': 0.06,
            'random_dir': 0.12
        },
        'Blade_Shadow_Vapor': {
            'speed_max': 0.04,
            'speed_min': 0.02,
            'vel_x_max': 0.03,
            'vel_x_min': -0.03,
            'vel_y_max': 0.24,
            'vel_y_min': 0.12,
            'vel_z_max': 0.12,
            'vel_z_min': 0.05,
            'random_dir': 0.12
        },
        'Blade_Ethereal_Mist': {
            'speed_max': 0.05,
            'speed_min': 0.02,
            'vel_x_max': 0.02,
            'vel_x_min': -0.02,
            'vel_y_max': 0.22,
            'vel_y_min': 0.10,
            'vel_z_max': 0.14,
            'vel_z_min': 0.06,
            'random_dir': 0.12
        }
    }

    blocks = text.split('--- !u!198 &')
    new_blocks = [blocks[0]]
    for b in blocks[1:]:
        go_id_m = re.search(r'm_GameObject: {fileID: (\d+)}', b)
        go_id = go_id_m.group(1) if go_id_m else ''
        name = go_names.get(go_id, '')
        if name in configs:
            cfg = configs[name]
            # 1. update startSpeed
            speed_pattern = r'(startSpeed:\s+serializedVersion: \d+\s+minMaxState: )\d+(\s+scalar: )[\d\.\-]+(\s+minScalar: )[\d\.\-]+'
            speed_replacement = r'\g<1>3\g<2>' + str(cfg['speed_max']) + r'\g<3>' + str(cfg['speed_min'])
            b = re.sub(speed_pattern, speed_replacement, b, count=1)
            
            # 2. update randomDirectionAmount
            b = re.sub(r'randomDirectionAmount: [\d\.\-]+', 'randomDirectionAmount: ' + str(cfg['random_dir']), b, count=1)
            
            # 3. update VelocityModule
            vel_idx = b.find('VelocityModule:')
            if vel_idx != -1:
                vel_part = b[vel_idx:]
                for axis, key_max, key_min in [('x', 'vel_x_max', 'vel_x_min'),
                                               ('y', 'vel_y_max', 'vel_y_min'),
                                               ('z', 'vel_z_max', 'vel_z_min')]:
                    ax_pattern = rf'(\n    {axis}:\s+serializedVersion: 2\s+minMaxState: )\d+(\s+scalar: )[\d\.\-]+(\s+minScalar: )[\d\.\-]+'
                    ax_replacement = r'\g<1>3\g<2>' + str(cfg[key_max]) + r'\g<3>' + str(cfg[key_min])
                    vel_part = re.sub(ax_pattern, ax_replacement, vel_part, count=1)
                b = b[:vel_idx] + vel_part
            print(f'Successfully updated {name} in {filepath}')
        new_blocks.append(b)

    new_text = '--- !u!198 &'.join(new_blocks)
    with open(filepath, 'w', encoding='utf-8') as f:
        f.write(new_text)

update_prefab('Assets/Characters/Boss/IgnisTim/VFX/DarknessIgnis_Sword_Flame.prefab')
update_prefab('Assets/Resources/DarknessIgnis_Sword_Flame.prefab')
print('Finished updating prefabs.')
