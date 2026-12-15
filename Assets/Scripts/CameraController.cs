using UnityEngine;
using UnityEngine.InputSystem;

public class CameraController : MonoBehaviour
{
    [Header("Ракурс W: Обзор стола и противника (видны только верхушки руки)")]
    public Vector3 forwardPosition = new Vector3(0f, 1.35f, -2.35f);
    public Vector3 forwardRotation = new Vector3(24f, 0f, 0f);

    [Header("Ракурс S: Взгляд вниз на свои карты в руке")]
    public Vector3 handPosition = new Vector3(0f, 1.15f, -2.2f);
    public Vector3 handRotation = new Vector3(52f, 0f, 0f);

    [Header("Плавность перехода")]
    public float smoothSpeed = 8f;

    private bool isLookingAtHand = false;

    void Start()
    {
        // Начинаем партию с обзора на противника и стол (позиция W)
        transform.position = forwardPosition;
        transform.eulerAngles = forwardRotation;
    }

    void Update()
    {
        if (Keyboard.current != null)
        {
            // W — смотрим прямо на противника и стол
            if (Keyboard.current.wKey.wasPressedThisFrame)
                isLookingAtHand = false;

            // S — опускаем взгляд на свои карты
            if (Keyboard.current.sKey.wasPressedThisFrame)
                isLookingAtHand = true;
        }

        Vector3 targetPos = isLookingAtHand ? handPosition : forwardPosition;
        Quaternion targetRot = Quaternion.Euler(isLookingAtHand ? handRotation : forwardRotation);

        transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * smoothSpeed);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * smoothSpeed);
    }
}
