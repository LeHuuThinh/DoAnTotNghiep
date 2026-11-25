/// <summary>
/// Interface cho các đối tượng tấn công không kế thừa EnemyAIBase (ví dụ Training Dummy)
/// để hệ thống Parry của Player có thể ngắt đòn và tắt hitbox ngay khi gạt đòn thành công.
/// </summary>
public interface IParryInterruptible
{
  void OnParried();
}
