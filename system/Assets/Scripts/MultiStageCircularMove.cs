using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public struct CircularMovementStage
{
    public float startAngle; // Start angle in degrees
    public float endAngle; // End angle in degrees
    public float distanceFromCenter; // Distance from the center point
    public float duration; // Duration of this stage
}

public class MultiStageCircularMove : MonoBehaviour
{
    public List<CircularMovementStage> stages = new List<CircularMovementStage>();
    private int currentStageIndex = 0;
    private float startTime;

    void Start()
    {
        if (stages.Count > 0)
        {
            StartStage(currentStageIndex);
        }
        else
        {
            Debug.LogError("No stages defined for circular movement");
        }
    }

    void StartStage(int index)
    {
        startTime = Time.time;
    }

    void Update()
    {
        if (currentStageIndex < stages.Count)
        {
            CircularMovementStage stage = stages[currentStageIndex];
            float t = (Time.time - startTime) / stage.duration;
            Vector3 currentPosition = CalculateCircularPosition(t, stage.startAngle, stage.endAngle, stage.distanceFromCenter);

            transform.position = currentPosition;

            // Check if the current stage is complete
            if (t >= 1.0f)
            {
                currentStageIndex++;
                if (currentStageIndex < stages.Count)
                {
                    StartStage(currentStageIndex);
                }
            }
        }
    }

    Vector3 CalculateCircularPosition(float t, float startAngle, float endAngle, float distance)
    {
        // Normalize angles to be between 0 and 360
        startAngle = NormalizeAngle(startAngle);
        endAngle = NormalizeAngle(endAngle);

        // Calculate the difference between the angles
        float deltaAngle = Mathf.DeltaAngle(startAngle, endAngle);

        // Determine the direction for shortest rotation
        float shortestAngle = startAngle + deltaAngle * t;

        // Convert to radians
        float radians = shortestAngle * Mathf.Deg2Rad;

        // Calculate x and z positions based on the distance and angle
        float x = Mathf.Sin(radians) * distance;
        float z = Mathf.Cos(radians) * distance;

        return new Vector3(x, 0, z); // Assuming motion in the XZ plane
    }

    float NormalizeAngle(float angle)
    {
        // Normalize the angle to be between 0 and 360 degrees
        angle = angle % 360;
        if (angle < 0)
            angle += 360;
        return angle;
    }

}
