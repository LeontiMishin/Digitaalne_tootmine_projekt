using UnityEngine;

public class Conveyor : MonoBehaviour
{
    public float speed = 1.5f;
    public Vector3 direction = Vector3.forward; // محلي بالنسبة للحزام

    void OnCollisionStay(Collision col)
    {
        Rigidbody rb = col.rigidbody;
        if (rb == null || rb.isKinematic) return;

        rb.WakeUp(); // يمنع توقف الجسم "النائم"
        Vector3 v = transform.TransformDirection(direction).normalized * speed;
        rb.linearVelocity = new Vector3(v.x, rb.linearVelocity.y, v.z);

        Debug.Log("Conveyor moving: " + col.gameObject.name);
    }
}