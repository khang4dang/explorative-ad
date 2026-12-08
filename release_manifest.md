# Release manifest

This source release accompanies the conditionally accepted IUI 2027 paper. The Unity project implements conversational inquiry during a 360° performance. The public results are aggregate quantitative summaries. The repository starts with a clean history assembled from reviewed copies.

## Included materials

| Location | Contents and origin |
| --- | --- |
| `system/Assets/` | Experiment 3 scene, scripts, mixer, material, render texture, XR configuration and project interoperation files. Matching Unity metadata preserves GUID references. The six media files are newly generated test fixtures. |
| `system/Packages/`, `system/ProjectSettings/` | The package manifest, dependency lock, pinned editor version, Android build scene and Unity project settings. The release clears project/account identifiers and local credential or stimulus locations. |
| `system/study-variant/` | Source differences for the second archived configuration that also ran conversational inquiry. Its historical package identifier includes `TraditionalAD`. Shared files come from the primary project. |
| `tools/verify_apk.py` | Local build check that reads the Android manifest and checks the package identity for the canonical Explorative AD filename. |
| `analysis/quantitative/` | A new questionnaire reproduction and sensitivity implementation, an adaptation of the original coded-trace statistics, private workbook readers, pinned Python dependencies and 14 aggregate result tables. |
| `analysis/runtime/` | An adaptation of the original timing and motion analysis, the three reproduced aggregate tables and a new clock-alignment sensitivity table. |
| Root documents | Project overview, paper citation, quantitative reproduction report, this manifest and Git exclusions. |

## Exclusions and replacements

| Excluded material | Reason and replacement |
| --- | --- |
| Performance video, soundtrack, recorded production AD and spoken study cues | The study archive provides no documented redistribution grant for those recordings. The release supplies a synthetic H.264 panorama, two silent WAV tracks and three generated cue tones. To run a performance, assign your own permitted media to the documented scene slots. [Stimulus setup](system/README.md#supply-a-permitted-stimulus) |
| Participant audio, images, logs, profiles, transcripts, consent and demographic records, original workbooks and row-level outputs | These are private study materials. The release provides input schemas or workbook layouts, runnable analysis code and group results. Recomputing results from the original records requires authorized access to them. [Analysis instructions](analysis_reproduction.md) |
| Embedded service credentials, account identifiers, private URLs and personalized instructions from the archives | The service loads a researcher-supplied key at runtime. Private URLs were cleared. The profile selector and individualized source strings were replaced with neutral values. [Credential setup](system/README.md#supply-a-local-credential) |
| Unity editor, package binaries, TextMesh Pro essential resources, simulator sample and SDK tooling | Obtain the pinned packages through Unity Hub and Package Manager and import the two named vendor resources. The project's serialized references were checked against the matching resource GUIDs. [Unity setup](system/README.md#open-the-project) |
| APKs, signing files, exported builds, Unity caches, logs, developer settings and private source history | Build a new APK from the reviewed source and verify its manifest locally. [Build check](system/README.md#run-a-headset-check) |
| Other experimental conditions, protocol and manuscript files, reviewer correspondence, interview analyses and figures containing study material | The release covers the Explorative AD interaction and quantitative analyses. The citation identifies the accompanying paper. |

## Dependency and rights notes

Use Unity 2022.3.50f1 with Android Build Support, SDK, NDK and OpenJDK. Unity resolves the registry packages pinned in the lockfile. The editor imports TextMesh Pro Essential Resources and the XR Device Simulator sample separately. Headset use requires compatible Quest controllers, microphone permission and API access for speech and vision. The analysis was checked with Python 3.12.16, NumPy 2.3.5, openpyxl 3.1.5 and base R 4.3.3. [Package lock](system/Packages/packages-lock.json) · [Python requirements](analysis/quantitative/requirements.txt)

The two archived Experiment 3 projects contain no project-level software license. No new license grant has been added. The paper citation credits its authors. Reuse permissions for the research code should be obtained from its rights holders. Unity's packages carry their own licenses. The archived XR Interaction Toolkit and TextMesh Pro packages identify the Unity Companion License. The Oculus and OpenXR packages distinguish source-code terms from other components. Third-party notices accompany the relevant Unity package distributions, including Unity's Newtonsoft JSON package. Obtain those packages and keep their notices with them.

## Verification boundary

Both conversational C# configurations compiled against the archived Unity and package assemblies with Android conditional compilation. The static checks covered scene references, asset and metadata pairs, the vendor resource GUIDs and the enabled build scene. The APK identity check was tested against authentic archived binaries. Editor import, a new Android player build, live API requests and in-headset playback have not been tested for this release. The quantitative reproduction report gives the numerical checks and the outcomes that could not be reconstructed. [Quantitative report](analysis_reproduction.md)
