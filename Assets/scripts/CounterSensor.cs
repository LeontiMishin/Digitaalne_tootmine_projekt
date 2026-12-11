using UnityEngine;

public class CounterSensor : MonoBehaviour
{
    public string sensorName = "Input";
    public int count;
    public System.Action<int> OnCountChanged;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Product")) return;
        count++;
        OnCountChanged?.Invoke(count);
    }
}