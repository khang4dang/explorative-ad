using System;
using System.IO;
using UnityEngine;
using UnityEngine.XR;

public class MetricsLogger : MonoBehaviour
{
    [Header("Sampling")]
    public float sampleInterval = 0.1f;

    [Header("360° Player Controller")]
    [Tooltip("Drag in your VideoPlayer360Controller here")]
    public VideoPlayer360Controller videoController;

    private float _nextSample;
    private Vector3 _lastEuler;
    private float _lastTime;
    private bool _logging;

    private StreamWriter _motionWriter;
    private StreamWriter _logWriter;

    void Start()
    {
        if (videoController == null)
            Debug.LogError("MetricsLogger: assign VideoPlayer360Controller!");

        // Prepare log folder
        string folder = Path.Combine(Application.persistentDataPath, "Metrics");
        Directory.CreateDirectory(folder);

        _motionWriter = new StreamWriter(Path.Combine(folder, "head_motion.csv"));
        _motionWriter.AutoFlush = true;
        _motionWriter.WriteLine("time,yaw,pitch,roll,angVelYaw,angVelPitch");

        string logPath = Path.Combine(folder,
            $"unity_logs_{DateTime.Now:yyyyMMdd_HHmmss}.txt");
        _logWriter = new StreamWriter(logPath);
        _logWriter.AutoFlush = true;
        Application.logMessageReceived += HandleUnityLog;

        // Subscribe to controller events:
        videoController.VideoStarted  += OnVideoStarted;
        videoController.VideoFinished += OnVideoFinished;

        // Don’t begin sampling until OnVideoStarted fires
        _nextSample = float.MaxValue;
    }

    private void OnVideoStarted()
    {
        Debug.Log("[Metrics] Video started → begin sampling");
        StartSystemVideoRecording();
        _logging    = true;
        _nextSample = Time.time;      // sample immediately
        _lastTime   = Time.time;
        _lastEuler  = Vector3.zero;
    }

    private void OnVideoFinished()
    {
        if (!_logging) return;

        SampleHeadMotion();              // final sample
        StopSystemVideoRecording();      // broadcast STOP
        StopLogging();                   // close & flush streams
    }

    void Update()
    {
    if (_logging && Time.time >= _nextSample)
    {
        SampleHeadMotion();
        _nextSample += sampleInterval;
    }
    }

    private void SampleHeadMotion()
    {
        float now = Time.time;
        float dt  = now - _lastTime;

        // Head rotation (new XR API)
        InputDevice head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
        if (!head.TryGetFeatureValue(CommonUsages.deviceRotation,
                                     out Quaternion rot))
            return;

        Vector3 euler = rot.eulerAngles;
        float dYaw    = DeltaAngle(euler.y, _lastEuler.y);
        float dPitch  = DeltaAngle(euler.x, _lastEuler.x);
        float angVy   = dYaw  / dt;
        float angVp   = dPitch/ dt;

        _motionWriter.WriteLine(
            $"{now:F3},{euler.y:F2},{euler.x:F2},{euler.z:F2},{angVy:F2},{angVp:F2}"
        );

        _lastEuler = euler;
        _lastTime  = now;
    }

    private float DeltaAngle(float a, float b)
    {
        float diff = a - b;
        if (diff > 180)  diff -= 360;
        if (diff < -180) diff += 360;
        return diff;
    }

    private void HandleUnityLog(string cond, string stack, LogType type)
        => _logWriter.WriteLine($"[{Time.time:F3}] {type}: {cond}");

    private void StopLogging()
    {
        _logging = false;
        Application.logMessageReceived -= HandleUnityLog;
        _motionWriter?.Close();
        _logWriter?.Close();
    }

    void OnApplicationQuit()
    {
        if (_logging) StopLogging();
    }
    
    // --------------------------------------
    // Oculus Quest system video capture helpers
    // --------------------------------------
 #if UNITY_ANDROID && !UNITY_EDITOR
     private void StartSystemVideoRecording()
     {
         using var up       = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
         var activity        = up.GetStatic<AndroidJavaObject>("currentActivity");
         var intentStart     = new AndroidJavaObject("android.content.Intent", "com.oculus.vrcapture.START_RECORDING");
         activity.Call("sendBroadcast", intentStart);
         Debug.Log("[Metrics] System video recording START broadcast sent");
     }
 
     private void StopSystemVideoRecording()
     {
         using var up      = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
         var activity       = up.GetStatic<AndroidJavaObject>("currentActivity");
         var intentStop     = new AndroidJavaObject("android.content.Intent", "com.oculus.vrcapture.STOP_RECORDING");
         activity.Call("sendBroadcast", intentStop);
         Debug.Log("[Metrics] System video recording STOP broadcast sent");
     }
 #else
     private void StartSystemVideoRecording() { }
     private void StopSystemVideoRecording()  { }
 #endif
}