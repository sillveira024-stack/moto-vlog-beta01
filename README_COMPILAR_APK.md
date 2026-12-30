# MOTOVLOG BETA — Projeto Unity 6 LTS (Android 3D)

Projeto Unity completo desenvolvido para **Unity 6 LTS (`6000.0.85f2`)** com **Universal Render Pipeline (URP)**, configurado em orientação **Horizontal (Landscape)** e **Português Brasileiro**.

## Estrutura do Projeto

- `Assets/Scenes/`: `00_Intro.unity`, `01_MainMenu.unity`, `02_CidadeBrasil.unity`
- `Assets/Scripts/`: Sistemas completos em C# (`Core`, `Vehicles`, `Player`, `Police`, `Phone`, `World`, `Audio`, `UI`, `Editor`)
- `Assets/Models/`: Modelos 3D `.fbx` detalhados criados no Blender (`AfricaTwin`, `BMW_S1000`, `Hornet600`, `Motorizada`, `Mobilete`, `Rider_Realistic`, `PoliceCar_PM`, `PoliceMoto_PM`, `CidadeBrasil_Terrain`, `FavelaHouse_Var1..3`, `UrbanBuilding_Sobrado`, `Oficina_Garage_Detailed`, `Posto_Combustivel_BR`, `Viaduto_Urbano_BR`, `MotoVlogBeta_IconStage`, postes, palmeiras, ponto de ônibus)
- `Assets/Textures/`: Mapas PBR 2048x2048 (`_BaseMap`, `_Normal`, `_MetallicGloss`, `_AO`), Skyboxes 4K (Dia, Pôr do Sol, Noite, Tempestade) e o ícone oficial do MotoVlog Beta preservado
- `Assets/Materials/`: Materiais URP Lit configurados e remapeados automaticamente nos `.fbx.meta`
- `Assets/Animations/`: Clipes e `AnimatorController`s
- `Assets/Audio/`: Loops de motor individuais por motocicleta (`Idle`, `Low`, `Mid`, `High`, `RevLimiter`, `Decel`), estouros de escapamento, sirenes da PM, áudio ambiente e chuva
- `Assets/Prefabs/` e `Assets/Resources/MotoVlogAssetCatalog.asset`
- `ProjectSettings/` e `Packages/`

## Como Gerar o APK Oficial (`MotoVlogBeta.apk`)

1. Abra o **Unity Hub** e adicione a pasta `MotoVlogBeta` utilizando o **Unity `6000.0.85f2` (LTS)** com o módulo **Android Build Support (SDK/NDK/OpenJDK)** instalado e sua conta/licença Unity ativa.
2. No menu superior da Unity, clique em:
   - **`MotoVlog Beta > Compilar APK (Build\MotoVlogBeta.apk)`**
   *(ou via File > Build Profiles > Android > Build)*
3. Ou execute via linha de comando:
   - Linux/macOS: `chmod +x Build/BuildAndroidAPK.sh && ./Build/BuildAndroidAPK.sh /caminho/para/Unity`
   - Windows: `"C:\Program Files\Unity\Hub\Editor\6000.0.85f2\Editor\Unity.exe" -batchmode -quit -projectPath . -buildTarget Android -executeMethod MotoVlogBeta.Editor.AndroidBuildTools.BuildAndroidAPK`

O arquivo compilado será gerado em `Build/MotoVlogBeta.apk` (`com.motovlogbeta.game`, ARM64 IL2CPP, Landscape).
