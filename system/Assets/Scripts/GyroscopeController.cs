using UnityEngine;  // This is required to access Unity's MonoBehaviour

public class GyroscopeController : MonoBehaviour
{
    // This method will be called by the JavaScript when gyroscope data is sent
    public void UpdateGyroscope(string data)
    {
        // Split the data string (which is in "x,y,z" format)
        string[] values = data.Split(',');
        float x = float.Parse(values[0]);  // Front-to-back tilt
        float y = float.Parse(values[1]);  // Left-to-right tilt
        float z = float.Parse(values[2]);  // Compass direction

        // Process the gyroscope data (e.g., rotate the camera or an object)
        Debug.Log($"Gyroscope Data: x = {x}, y = {y}, z = {z}");
    }
}
