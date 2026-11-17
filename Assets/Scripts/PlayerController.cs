using System.Collections.Generic;
using UnityEngine;

public class PlayerMove : MonoBehaviour
{
    public pathfinder pathfinder; // переменная для алгоритма поиска пути
    public Camera camera; // переменная для камеры


    public float playerSpeed = 10f;
    public float playerSize = 0.5f;
    


    // технические локальные переменные
    private int lastClickTime = 0;


    // переменные для построения пути
    public int clickFrames = 5; // максимальное время между кликами (в кадрах)
    private List<Vector3> currentPath;
    private int pathIndex;


    private void Awake()
    {
        pathfinder = Object.FindAnyObjectByType<pathfinder>();
    }

    private void FixedUpdate() // основные функции которые не нужно крутить так часто
    {

        if (currentPath == null || pathIndex >= currentPath.Count) return;

        Vector3 target = currentPath[pathIndex];
        // Y принудительно равен текущему — движение только по плоскости XZ
        target.y = getDeepestPoint() + 0.35f;

        transform.rotation = Quaternion.LookRotation(target - new Vector3(transform.position.x, target.y, transform.position.z)) * Quaternion.Euler(new Vector3(-90, 0, 0));

        transform.position = Vector3.MoveTowards(
            transform.position, target, playerSpeed * Time.deltaTime);

        if (Vector3.Distance(transform.position, target) < 0.05f)
            pathIndex++;


        lastClickTime--;
    }

    void LateUpdate() // функции, которые нужно обрабатывать здесь и сейчас
    {
        if (Input.GetMouseButtonDown(0)) // ждем двойного клика и строем путь к месту клика
        {
            if (lastClickTime > 0)
            {
                currentPath = pathfinder.FindPath(transform.position, getMouseClickPossition());

                pathIndex = 0;
                lastClickTime = -1;
            }

            lastClickTime = clickFrames;
        }
        
    }

    Vector3 getMouseClickPossition() // получает точку, куда нажал игрок (сталкивается только с объектами с тэгом ground)
    {
        Ray ray = camera.ScreenPointToRay(Input.mousePosition);
        RaycastHit[] hits = Physics.RaycastAll(ray, Mathf.Infinity);

        foreach (RaycastHit hit in hits) {
            if (hit.collider.CompareTag("Ground"))
            {
                
                return hit.point;
            }
        }
        
        return transform.position;
    }

    float getDeepestPoint()
    {
        RaycastHit hit;
        if (Physics.Raycast(transform.position, Vector3.down, out hit, Mathf.Infinity))
        {
            return hit.point.y;
        }

        return transform.position.y;
    }
}
