using System;
using System.Collections.Generic;
using UnityEngine;

namespace MotoVlogBeta.Core
{
    public enum CameraViewMode
    {
        TerceiraPessoa = 0,
        PrimeiraPessoa = 1,
        RostoPiloto = 2
    }

    public enum ControlScheme
    {
        Setas = 0,
        VolanteVirtual = 1,
        Inclinometro = 2
    }

    public enum WeatherPreset
    {
        Ensolarado = 0,
        Nublado = 1,
        ChuvaLeve = 2,
        Tempestade = 3
    }

    public enum MotorcycleId
    {
        AfricaTwin = 0,
        BMW_S1000 = 1,
        Hornet600 = 2,
        Motorizada = 3,
        Mobilete = 4
    }

    [Serializable]
    public class BikeCustomizationData
    {
        public int bikeIndex;
        public string primaryColorHex = "#D81B22";
        public string secondaryColorHex = "#EAECEF";
        public string rimColorHex = "#24262B";
        public int exhaustStyle = 0; // 0=Original, 1=Esportivo Titânio, 2=Só o Cano
        public float suspensionOffset = 0.0f; // -0.04 rebaixada .. +0.04 elevada
        public bool showMirrors = true;
        public bool showRearFender = true;
        public bool neonEnabled = false;
        public string neonColorHex = "#1A8CFF";
    }

    [Serializable]
    public class GameSettingsData
    {
        public int graphicsQuality = 2; // 0=Baixo, 1=Médio, 2=Alto, 3=Ultra
        public float masterVolume = 0.85f;
        public float engineVolume = 0.90f;
        public float ambientVolume = 0.70f;
        public float policeVolume = 0.85f;
        public float steeringSensitivity = 1.0f;
        public CameraViewMode defaultCamera = CameraViewMode.TerceiraPessoa;
        public ControlScheme controlScheme = ControlScheme.Setas;
        public int selectedBikeIndex = 0;
        public float preferredTimeOfDay = 14.5f;
        public WeatherPreset preferredWeather = WeatherPreset.Ensolarado;
        public bool autoDayNightCycle = true;
        public int motovlogSubscribers = 1250;
        public float bestWheelieMeters = 0f;
        public int totalPoliceEscapes = 0;
        public List<BikeCustomizationData> customizations = new List<BikeCustomizationData>();

        public BikeCustomizationData GetCustomization(int index)
        {
            EnsureDefaultCustomizations();
            foreach (var c in customizations)
            {
                if (c.bikeIndex == index) return c;
            }
            var created = new BikeCustomizationData { bikeIndex = index };
            customizations.Add(created);
            return created;
        }

        public void EnsureDefaultCustomizations()
        {
            if (customizations == null) customizations = new List<BikeCustomizationData>();
            string[] primaries = { "#DB1A1F", "#F2F4F8", "#E09E0D", "#1A73D9", "#D11E26" };
            string[] secondaries = { "#F4F4F6", "#1447D9", "#1E2024", "#1E1E20", "#F0F0F0" };
            string[] rims = { "#D1A638", "#1F2126", "#282A30", "#C8CCD1", "#D6D8DC" };

            for (int i = 0; i < 5; i++)
            {
                bool found = false;
                for (int j = 0; j < customizations.Count; j++)
                {
                    if (customizations[j].bikeIndex == i) { found = true; break; }
                }
                if (!found)
                {
                    customizations.Add(new BikeCustomizationData
                    {
                        bikeIndex = i,
                        primaryColorHex = primaries[i],
                        secondaryColorHex = secondaries[i],
                        rimColorHex = rims[i],
                        exhaustStyle = 0,
                        suspensionOffset = 0f,
                        showMirrors = true,
                        showRearFender = true,
                        neonEnabled = false,
                        neonColorHex = "#1A8CFF"
                    });
                }
            }
        }
    }
}
