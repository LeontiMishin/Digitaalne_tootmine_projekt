using UnityEngine;
using System.Collections;

public class RobotPickPlace : MonoBehaviour
{
    public Transform gripper;
    public Transform[] boxes;      // الصناديق، الأعلى أولًا
    public Transform dropPoint;
    public float liftHeight = 0.8f;
    public float moveTime = 1f;
    public float waitBetween = 2f;

    IEnumerator Start()
    {
        foreach (Transform box in boxes)
        {
            Rigidbody rb = box.GetComponent<Rigidbody>();
            rb.isKinematic = true;

            // الذهاب للصندوق
            yield return MoveTo(box.position + Vector3.up * liftHeight);
            yield return MoveTo(box.position);
            box.SetParent(gripper);

            // الرفع والنقل
            yield return MoveTo(gripper.position + Vector3.up * liftHeight);
            yield return MoveTo(dropPoint.position + Vector3.up * liftHeight);
            yield return MoveTo(dropPoint.position);

            // الإفلات على الحزام
            box.SetParent(null);
            rb.isKinematic = false;

            yield return MoveTo(dropPoint.position + Vector3.up * liftHeight);
            yield return new WaitForSeconds(waitBetween);
        }
    }

    IEnumerator MoveTo(Vector3 target)
    {
        Vector3 start = gripper.position;
        float t = 0;
        while (t < 1)
        {
            t += Time.deltaTime / moveTime;
            gripper.position = Vector3.Lerp(start, target, Mathf.SmoothStep(0, 1, t));
            yield return null;
        }
    }
}