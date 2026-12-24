using ErccDev.Foundation.Input.UGUI;
using UnityEngine;

/// <summary>Moves this object with the on-screen stick or a real gamepad: both arrive through TouchGamepadInput.</summary>
public class TouchSampleMover : MonoBehaviour
{
    [SerializeField] TouchGamepadInput input;
    [SerializeField] float speed = 4f;

    void Update()
    {
        if (input != null)
            transform.position += (Vector3)input.Move * (speed * Time.deltaTime);
    }
}
