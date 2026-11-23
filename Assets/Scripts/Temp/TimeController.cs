using UnityEngine;

public class TimeController : MonoBehaviour
{
    // Сохраняем стандартный шаг физики (обычно 0.02 сек)
    private float defaultFixedDeltaTime;

    void Start()
    {
        defaultFixedDeltaTime = Time.fixedDeltaTime;
    }

    void Update()
    {
        // Нажатие на "1" (верхний ряд или Numpad) -> скорость x1
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
        {
            SetTimeScale(1f);
        }
        // Нажатие на "2" -> скорость x5
        else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
        {
            SetTimeScale(5f);
        }
        // Нажатие на "3" -> скорость x20
        else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
        {
            SetTimeScale(20f);
        }
    }

    private void SetTimeScale(float scale)
    {
        Time.timeScale = scale;
        // Корректируем частоту расчёта физики, чтобы избежать багов при x20
        Time.fixedDeltaTime = defaultFixedDeltaTime * scale;
    }
}