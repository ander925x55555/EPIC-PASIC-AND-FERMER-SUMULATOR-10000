using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;


public class FollowPlayer : MonoBehaviour 
{
    public Vector3 offset = new Vector3(5, 2, 3);
    
    public GameObject player;


    private float scroll = 1;
    public float scrollSpeed = 1;
    public float maxDistantingLimit = 5;



    void Start()
    {
        
    }

    void LateUpdate()
    {
        // получаем прокрутку мышкой
        scroll -= Input.GetAxis("Mouse ScrollWheel") * scrollSpeed; 
        if (scroll < 1)
        {
            scroll = 1;
        }
        else if (scroll > maxDistantingLimit)
        {
            scroll = maxDistantingLimit;
        }

        // наводим камеру на игрока
        transform.position = player.transform.position + offset * scroll;
        transform.LookAt(player.transform.position);
    }
}
