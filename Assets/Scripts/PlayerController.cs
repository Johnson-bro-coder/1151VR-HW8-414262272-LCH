using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerController : MonoBehaviour
{
    private Rigidbody2D rigid2D;
    private Animator animator;

    public float jumpForce = 14.5f;
    public float walkForce = 45.0f;
    public float maxWalkSpeed = 3.2f;

    private void Start()
    {
        Application.targetFrameRate = 60;
        this.rigid2D = GetComponent<Rigidbody2D>();
        this.animator = GetComponent<Animator>();
    }

    private void Update()
    {
        // 跳躍（僅於垂直速度接近 0 時允許跳躍，避免空中連跳）
        if (Input.GetKeyDown(KeyCode.Space) && Mathf.Abs(this.rigid2D.linearVelocity.y) < 0.01f)
        {
            if (this.animator != null)
            {
                this.animator.SetTrigger("JumpTrigger");
            }
            this.rigid2D.AddForce(transform.up * this.jumpForce, ForceMode2D.Impulse);
        }

        // 左右移動（支援方向鍵與 A / D）
        int key = 0;
        if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) key = 1;
        if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) key = -1;

        // 角色速度限制
        float speedx = Mathf.Abs(this.rigid2D.linearVelocity.x);
        if (speedx < this.maxWalkSpeed)
        {
            this.rigid2D.AddForce(transform.right * key * this.walkForce);
        }

        // 依行進方向翻轉角色（localScale.x = ±1）
        if (key != 0)
        {
            transform.localScale = new Vector3(key, 1f, 1f);
        }

        // 依角色速度調整動畫播放速度
        if (this.animator != null)
        {
            if (Mathf.Abs(this.rigid2D.linearVelocity.y) < 0.01f)
            {
                this.animator.speed = speedx / 2.0f;
            }
            else
            {
                this.animator.speed = 1.0f;
            }
        }

        // 掉出畫面時重新載入遊戲場景
        if (transform.position.y < -10f)
        {
            SceneManager.LoadScene("GameScene");
        }
    }

    // 碰到終點旗（Trigger）切換至過關畫面
    private void OnTriggerEnter2D(Collider2D other)
    {
        Debug.Log("終點");
        SceneManager.LoadScene("ClearScene");
    }
}
