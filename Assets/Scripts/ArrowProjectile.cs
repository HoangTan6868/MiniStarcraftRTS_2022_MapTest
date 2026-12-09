using UnityEngine;

public class ArrowProjectile : MonoBehaviour
{
    public float speed = 8f;
    private Health target;
    private float damage;

    // Hàm khởi tạo được gọi ngay khi Tower bắn ra mũi tên
    public void Setup(Health targetEnemy, float arrowDamage)
    {
        target = targetEnemy;
        damage = arrowDamage;
    }

    void Update()
    {
        // Nếu mục tiêu đã chết giữa đường thì hủy mũi tên
        if (target == null || target.IsDead)
        {
            Destroy(gameObject);
            return;
        }

        // Hướng bay từ mũi tên tới mục tiêu
        Vector3 direction = (target.transform.position - transform.position).normalized;
        
        // Xoay đầu mũi tên hướng theo chiều bay (giả sử sprite gốc mũi tên hướng sang phải)
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        // Bay thẳng về phía mục tiêu
        transform.position += direction * speed * Time.deltaTime;

        // Kiểm tra va chạm khi mũi tên bay sát mục tiêu
        if (Vector2.Distance(transform.position, target.transform.position) <= 0.25f)
        {
            target.TakeDamage(damage);
            Destroy(gameObject);
        }
    }
}