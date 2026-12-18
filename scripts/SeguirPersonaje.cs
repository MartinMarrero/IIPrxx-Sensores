using UnityEngine;

public class SeguirPersonaje : MonoBehaviour
{
    [SerializeField] Transform objetivo;
    [SerializeField] Vector3 desplazamiento = new Vector3(0f, 3f, -5.5f);
    [SerializeField] float suavizado = 6f;

    void LateUpdate()
    {
        if (objetivo == null) return;
        Vector3 destino = objetivo.position + desplazamiento;
        transform.position = Vector3.Lerp(transform.position, destino, suavizado * Time.deltaTime);
    }
}