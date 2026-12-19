# Ready or Not Shields

SPT 4.1.6 Â· Version 0.6.9

## Build

Use the .NET 10 SDK and the .NET Framework 4.7.2 targeting pack. In PowerShell, point SPTRoot at your SPT installation and build all three projects.

```powershell
$env:SPTRoot = 'D:\Games\SPT'
dotnet build Client -c Release
dotnet build Server -c Release
dotnet build Fika -c Release -p:FikaAssembly=D:/BuildRefs/Fika.Core.dll
```

Open the Unity folder with Unity 2022.3.43f1. Create the Build directory beside Unity before running the editor build methods ShieldBuild.Run, ClearViewportBuild.Run and VantBuild.Run. The baked hand and shield motion is embedded from the three motion files in Client. The optional Python preparation scripts use RON_EXPORT for extracted input files.

## Install

Copy Hawks.RonShields.Client.dll and the three hawks.ron.*.bundle files to BepInEx/plugins/Hawks-RoNShields/. Rename Hawks.Shields.Fika.dll to Hawks.Shields.Fika.module and place it in the same client folder. Copy Hawks.RonShields.Server.dll to SPT_Runtime/user/mods/Hawks-RoNShields/.

## 0.6.8

Kollontay's security guards now spawn with a Ballistic Shield or an HRT Ballistic Shield and a sidearm, including when APBS is installed. Prapor LL3 now sells the Vant LM C, LM O and VM. Peacekeeper LL3 sells the Ballistic Shield and HRT Ballistic Shield. You can adjust body and viewport durability separately in F12. Both settings inherit your previous multiplier, and existing shields keep their current condition.

## 0.6.7

Fixed the sidearm alignment other players see when you raise a shield in Fika. The pistol's grip follows the right wrist, and the player's native right-arm pose is used when the grip marker is unavailable. Ballistic Shields now writes a single line after loading.

## 0.6.6

Remote shields now use Fika's observed-player animation pass. Raising the shield selects the hand model and stowing it restores the back model. The bridge reuses existing equipment events and adds no polling or extra packets. Built against Fika.Core 2.4.6.

## 0.6.5

The refreshed 0.6.5 package removes development traces for shield poses, shots, impacts, AI operations and the startup plugin inventory.

Optional Fika support is included in the client folder. Package the Fika build output Hawks.Shields.Fika.dll beside the client as Hawks.Shields.Fika.module. Ordinary SPT installations do not need Fika. For co-op, use the same shield package on all peers and remove the old standalone shield addon. The bridge targets Fika.Core 2.4.6.

Shield changes are sent on equipment and carry events. Joining players request the current shield states. The bridge also routes shield hits and durability changes. This release has been compiled against Fika; multiplayer interoperability has not been independently confirmed.

## 0.6.4

First-person shields follow the solved left wrist throughout draw, carry, and stow using the grip spacing from each animation. Includes diagnostics for shield positioning and AI weapon switching and reloading.

## 0.6.1

Both Vant LM variants occupy 3¡Á4 inventory cells. Updated baked shield poses are shared across first-person, third-person, AI and character previews.

## 0.6.0 beta

Adds Vant LM C, Vant LM O, and Vant VM, plus shield settings and optional A.S.S. compatibility. The Vant asset build uses the separately sourced models listed by prepare_vant.py. Those source models are excluded from this repository.
