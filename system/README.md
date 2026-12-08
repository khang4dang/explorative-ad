# Explorative AD for Unity

The project in this directory implements a spoken question-and-answer interface for a 360° video on a Meta Quest headset with Touch controllers. It uses a freshly rendered camera view, a microphone recording and an external speech and vision service. The included clip displays synthetic color bars. The musical, its soundtrack and the recorded description are excluded.

## Open the project

1. Install Unity **2022.3.50f1** (revision `c3db7f8bf9b1`) in Unity Hub with Android Build Support, Android SDK & NDK Tools and OpenJDK. Select **Add project from disk** and choose `system/`. [Unity editor download](https://unity.com/releases/editor/whats-new/2022.3.50f1) · [Android setup for Unity 2022.3](https://docs.unity3d.com/2022.3/Documentation/Manual/android-sdksetup.html)
2. Let Package Manager restore `Packages/manifest.json` and `Packages/packages-lock.json`. The project pins XR Management 4.5.1, XR Interaction Toolkit 2.6.4, OpenXR 1.12.1, Oculus XR Plugin 4.3.0, Input System 1.11.2, TextMesh Pro 3.0.7 and Unity’s Newtonsoft JSON package 3.2.1. The serialized Android XR loader is OpenXR. Player Settings use Android minimum API level 29 and automatic target API level.
3. Before saving the study scene, import **Window → TextMeshPro → Import TMP Essential Resources**. In **Window → Package Manager → XR Interaction Toolkit → Samples**, import **XR Device Simulator** from version 2.6.4 into its default location. The scene’s font, the project's input-action reference and the simulator prefab resolve through these imports. Keep the packages' supplied licenses and notices with the local imports. [TextMesh Pro guide](https://docs.unity3d.com/Packages/com.unity.textmeshpro@3.0/manual/index.html) · [XR Device Simulator guide](https://docs.unity3d.com/Packages/com.unity.xr.interaction.toolkit@2.6/manual/xr-device-simulator-overview.html)
4. Open `Assets/Scenes/Experiment 3_Explorative AD_Quest.unity`. To try the voice interface, set **TextToSpeechPlayer → Voice** to a supported voice such as `alloy` and **Max Duration Seconds** to `600`. The archive serialized an empty voice and a zero-length PCM buffer. The profile-manager reference in this scene is empty. With this wiring the request uses the scripts’ fallback prompts.
5. For a service test, select **OpenAIService → Model Name** and use an available image-capable Chat Completions model that accepts streaming, `temperature=0.7` and `max_tokens=2048`. The archived inspector contains `gpt-5-mini`. The other interactive source configuration contains `gpt-4o-mini`. A local change of model or voice is an experimental choice to record with new results. Access to the answer model, `gpt-4o-transcribe` transcription and `gpt-4o-mini-tts` speech must be available on the researcher's API account.

## Supply a local credential

At startup the service reads `OPENAI_API_KEY` from the Unity process environment. It also accepts a one-line `openai-api-key.txt` under `Application.persistentDataPath` when the environment variable is empty. Use either source for a personal test. For the editor, launch it from an environment where the variable has been set by your credential manager. An editor started from an already running Hub can inherit a different environment.

For a private test on a clean Quest, build the app, verify its identity as described below, then install and launch it once to create the app data directory. With developer mode and USB debugging enabled, copy your own credential file to the app-specific directory and restart the app.

```sh
adb push /path/to/private/openai-api-key.txt /sdcard/Android/data/com.DefaultCompany.Experiment3_ExplorativeAD_Quest/files/openai-api-key.txt
```

Keep the key outside Unity assets, project settings and distributable builds. Requests from the headset send recorded speech, camera content and question text to the configured API service. The implementation also saves audio, frames, conversations and timing records under the app’s persistent data directory. Use a clean device or app data directory for new sessions and keep those generated files private.

## Supply a permitted stimulus

| Scene component | Release fixture | To use your own media |
| --- | --- | --- |
| 360 Video Player → Video Clip | `Assets/360 Video/Test panorama.mp4`, 60 seconds of 640 × 320 H.264 color bars | Import your licensed equirectangular video and assign it as the clip. Leave the controller's Video Path empty for local playback. |
| Music_Audio Source → AudioClip | `Assets/Audio/Test soundtrack.wav`, 60 seconds of silence | Assign your own synchronized audio track. Check the routing of any embedded audio on the video player to prevent duplicate playback. |
| Spatial AD → AudioClip | `Assets/Audio/Test description.wav`, silence on an inactive object | If your own setup uses this component, provide a description you have permission to use. |
| AudioRecorder → Listening Prompt, Follow Up Prompt, Playback Prompt | Three generated tones at 520, 720 and 340 Hz, respectively | Assign audible cues in the same slots. The short tones identify the listening, follow-up decision and return-to-playback states. Spoken prompts can explain the controls to a new viewer. |

These six assets were created for this release. Their import metadata preserves the scene references. Keep `.meta` files with project assets. When using a different duration, review the scene's VideoTiming start and end settings and the lengths of the paired tracks.

## Run a headset check

Switch to **File → Build Settings → Android**. Check the selected scene and choose **Build**. Save the output outside the repository as `Experiment3_ExplorativeAD_Quest.apk`. From the repository root, verify the APK manifest before installing it. The verification tool uses `aapt` from Android SDK Build Tools on your path, or the `AAPT` environment variable.

```sh
python3 tools/verify_apk.py /path/to/Experiment3_ExplorativeAD_Quest.apk
```

On a compatible test headset, allow microphone access. Use the right controller's A button to toggle playback. With the video and soundtrack paused, press B to begin an inquiry. After the listening cue, ask about a visible feature. At the follow-up cue, use left secondary (Y) to continue or left primary (X) to return to playback. Check that the headset produces audio and that the request completes before interpreting timing logs.

## Alternative interactive source recorded during the study

Some saved inquiry records use a second Android package name containing `TraditionalAD`. Its archived scene also enables the voice inquiry manager, image capture, transcription and speech reply. The differing conversational scripts, scene, metadata and settings are in `study-variant/overrides/`. To inspect this configuration as a Unity project, start from a clean checkout and run the following from the repository root with Python 3.8 or later and a new destination outside the project.

```sh
python3 system/study-variant/materialize_inquiry.py /path/to/new/inquiry-project
```

The materializer copies shared assets, packages and settings, removes the first configuration’s scene and profile-manager source, and applies the archived differences. All study audio slots use the same public fixtures. The historical package name is preserved to identify the source.

## Differences from the local archives

The release removes embedded credentials, private stimulus and redirect URLs, Unity cloud links and the original personal profile selector. Project settings have fresh product GUIDs. The WebGL end handler skips redirection when its optional URL is empty. Both archived scenes leave the transcript widget unassigned. Each delta was appended to the answer buffer, then the widget update threw an exception before the per-delta speech call. The release returns from the callback at that point. The completed answer still goes to speech synthesis. Assigning a transcript widget enables the archived per-delta display and speech calls as well as the completed-answer speech call.

The second configuration's source contained individualized description and voice instructions. Its release copy substitutes short, generic instructions in the legacy description method and speech payloads. The main scene can be used without a profile. To try your own preferences in a private experiment, attach `ProfileManager` to a scene object, assign the reference on `VoiceAIManager`, choose its **Active Profile Slug** and supply a JSON file of that name in the local app's `UserProfile/` directory. See the field definitions in `Assets/Scripts/ProfileManager.cs` for the prompt, target word count, voice and speech instructions. Keep personal profiles outside version control.

Unity and its packages are obtained under their own licenses. XR Interaction Toolkit and TextMesh Pro ship with Unity Companion License notices. Package-specific third-party notices accompany the Unity distributions, including font and sprite attribution in the imported TextMesh Pro resources. The release includes project settings and project-specific C# scripts, 360° material and render-texture settings, WebGL interoperation scripts and newly generated fixtures. Package Manager and the vendor imports supply the simulator, fonts and SDK components.

Both configurations were materialized and their C# sources compiled against archived Unity and package assemblies with Android conditional compilation. Static checks resolved the build scenes, local scene object references and serialized asset GUIDs against project files, pinned packages and the two vendor imports. A Unity editor import, fresh Android build, live API round trip and headset playback remain unverified.
