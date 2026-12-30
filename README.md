# MOTOVLOG BETA — Unity 6 LTS (Android 3D)

Simulador 3D de motocicletas brasileiras feito na **Unity `6000.0.85f2` (LTS)** com **Universal Render Pipeline (URP)**, gráficos PBR, idioma **Português Brasileiro** e orientação **Horizontal (Landscape)**.

## Compilar o `MotoVlogBeta.apk`

### Opção 1: Pelo GitHub Actions (na nuvem)

1. No repositório no GitHub, abra **Settings → Secrets and variables → Actions → New repository secret**.
2. Crie o secret **`UNITY_LICENSE`** colando o conteúdo do seu arquivo `Unity_lic.ulf`:
   - Windows: `C:\ProgramData\Unity\Unity_lic.ulf`
   - macOS: `/Library/Application Support/Unity/Unity_lic.ulf`
   - Linux: `~/.local/share/unity3d/Unity/Unity_lic.ulf`
   *(Para gerar o `Unity_lic.ulf` gratuitamente: abra o Unity Hub logado na sua conta → ícone de engrenagem/Preferências → **Licenses → Add → Get a free personal license**).*
3. Abra a aba **Actions → Build MotoVlog Beta Android APK → Run workflow**.
4. Ao concluir, baixe o artefato **`MotoVlogBeta-APK`** contendo o `MotoVlogBeta.apk`.

### Opção 2: Diretamente no Unity Editor (PC/Mac)

1. Abra esta pasta no **Unity Hub** usando o **Unity `6000.0.85f2` (LTS)** com o módulo **Android Build Support (SDK/NDK/OpenJDK)**.
2. No menu superior da Unity, clique em **`MotoVlog Beta > Compilar APK (Build\MotoVlogBeta.apk)`** (ou execute `./Build/BuildAndroidAPK.sh /caminho/para/Unity`).
3. O APK será gerado em `Build/MotoVlogBeta.apk` (`com.motovlogbeta.game`, ARM64 IL2CPP, Landscape).
