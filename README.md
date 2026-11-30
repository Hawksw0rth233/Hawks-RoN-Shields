# Ready or Not Shields

SPT 4.1.6 Â· Version 0.6.4

## Build

Use the .NET 10 SDK and the .NET Framework 4.7.2 targeting pack. In PowerShell, point SPTRoot at your SPT installation and build both projects.

```powershell
$env:SPTRoot = 'D:\Games\SPT'
dotnet build Client -c Release
dotnet build Server -c Release
```

Open the Unity folder with Unity 2022.3.43f1. Create the Build directory beside Unity before running the editor build methods ShieldBuild.Run, ClearViewportBuild.Run and VantBuild.Run. The baked hand and shield motion is embedded from the three motion files in Client. The optional Python preparation scripts use RON_EXPORT for extracted input files.

## Install

Copy Hawks.RonShields.Client.dll and the three hawks.ron.*.bundle files to BepInEx/plugins/Hawks-RoNShields/. Copy Hawks.RonShields.Server.dll to SPT_Runtime/user/mods/Hawks-RoNShields/.

## 0.6.4

First-person shields follow the solved left wrist throughout draw, carry, and stow using the grip spacing from each animation. Includes diagnostics for shield positioning and AI weapon switching and reloading.

## 0.6.1

Both Vant LM variants occupy 3¡Á4 inventory cells. Updated baked shield poses are shared across first-person, third-person, AI and character previews.

## 0.6.0 beta

Adds Vant LM C, Vant LM O, and Vant VM, plus shield settings and optional A.S.S. compatibility. The Vant asset build uses the separately sourced models listed by prepare_vant.py. Those source models are excluded from this repository.
