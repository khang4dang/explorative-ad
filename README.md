# Explorative AD

Explorative AD lets a blind or low-vision viewer pause a 360° musical performance, ask about the current headset view, hear a spoken answer and ask a follow-up before resuming playback. This repository accompanies *Explorative AD: Toward Conversational Audio Description for a 360° VR Musical Experience with Blind and Low-Vision Viewers*, conditionally accepted to ACM IUI 2027. The authors are Khang Dang, Prajwal Shah and Sooyeon Lee.

## Run or inspect the system

Open `system/` as the project root with Unity 2022.3.50f1 and Android Build Support. The repository supplies a generated panorama and audio fixtures. Use material you have permission to process for a full performance and supply your own API credentials locally. The setup guide covers model configuration, Unity resource imports, Quest controls and the archived configurations of the conversational system. [Unity setup](system/README.md)

The source comes from Experiment 3 study-era archives. The records support two Android package identities for sessions using conversational inquiry. A session-by-session mapping to an exact source commit or deployed binary remains unverified. For builds of the primary project, the included checker compares the intended APK filename with the Android package ID in its manifest. [APK verification script](tools/verify_apk.py)

## Reproduce the quantitative analysis

The repository includes the paired 1–5 questionnaire analysis, its sensitivity checks, quantitative summaries of the coded interaction trace, and descriptive runtime and motion analyses. The commands take private inputs by path. The checked-in results are group summaries. [Reproduction report](analysis_reproduction.md)

## Reuse and citation

The release manifest records the included files, substitutions, third-party dependencies and rights status. Cite the accompanying paper using the metadata in this repository. [Release manifest](release_manifest.md) · [Citation metadata](CITATION.cff)
