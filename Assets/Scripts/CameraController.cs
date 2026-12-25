using UnityEngine;

public class CameraController : MonoBehaviour
{
    public GameObject player;

    private void Start()
    {
        if (this.player == null)
        {
            this.player = GameObject.Find("cat");
        }
    }

    private void Update()
    {
        if (this.player == null)
        {
            return;
        }

        Vector3 playerPos = this.player.transform.position;
        transform.position = new Vector3(
            transform.position.x,
            playerPos.y,
            transform.position.z
        );
    }
}
