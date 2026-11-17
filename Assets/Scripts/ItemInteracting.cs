using UnityEngine;

public class BuildingsInteracting : MonoBehaviour
{
    public Camera camera;
    public float clickableDistance = 1f;
    public float outlineWidth = 5f;

    private Outline currentOutline;

    void LateUpdate()
    {
        GameObject target = GetClickableObject();

        // Вызываем ВСЕГДА, даже если target == null, чтобы снимать подсветку
        HandleHighlight(target);

        if (target != null)
        {
            if (Physics.CheckSphere(transform.position, clickableDistance))
            {
                if (Input.GetMouseButtonDown(1))
                {
                    Destroy(target);
                }
            }
        }
    }

    private void HandleHighlight(GameObject target)
    {
        // Ищем Outline на объекте или его дочерних объектах
        Outline newOutline = target != null ? target.GetComponentInParent<Outline>() : null;
        if (newOutline == null && target != null)
        {
            newOutline = target.GetComponentInChildren<Outline>();
        }

        if (newOutline == currentOutline)
            return;

        if (currentOutline != null)
        {
            currentOutline.enabled = false;
        }

        currentOutline = newOutline;

        if (currentOutline != null)
        {
            currentOutline.OutlineColor = Color.white;
            currentOutline.OutlineWidth = outlineWidth;
            currentOutline.enabled = true;
            Debug.Log("Подсветили: " + target.name);
        }
    }

    private GameObject GetClickableObject()
    {
        if (camera == null) return null;

        Ray ray = camera.ScreenPointToRay(Input.mousePosition);
        RaycastHit[] hits = Physics.RaycastAll(ray, Mathf.Infinity);

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.CompareTag("Clickable"))
            {
                return hit.collider.gameObject;
            }
        }

        return null;
    }
}
