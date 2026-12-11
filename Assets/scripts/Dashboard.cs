using UnityEngine;
using TMPro;

public class Dashboard : MonoBehaviour
{
    public CounterSensor inputSensor;
    public CounterSensor outputSensor;
    public TMP_Text inputText, outputText, diffText;

    void Update()
    {
        inputText.text = "In: " + inputSensor.count;
        outputText.text = "Out: " + outputSensor.count;
        diffText.text = "Diff: " + (inputSensor.count - outputSensor.count);
    }
}