using System;
using UnityEngine;
using MotoVlogBeta.Core;

namespace MotoVlogBeta.Vehicles
{
    [CreateAssetMenu(fileName = "MotorcycleSpec", menuName = "MotoVlog Beta/Motorcycle Spec")]
    public class MotorcycleSpec : ScriptableObject
    {
        public MotorcycleId id;
        public string displayName;
        public string categoryLabel;
        [TextArea] public string descriptionPtBr;
        public int engineCc;
        public float horsePower;
        public float maxSpeedKmh = 180f;
        public float massKg = 190f;
        public float peakTorqueNm = 90f;
        public float engineForceN = 2600f;
        public float brakeForceN = 3600f;
        public float maxSteerAngle = 32f;
        public float maxLeanAngle = 42f;
        public float wheelieTorqueN = 1850f;
        public float wheelieTargetAngle = 46f;
        public float suspensionTravel = 0.16f;
        public float suspensionSpring = 28000f;
        public float suspensionDamper = 3200f;
        public float maxRpm = 12000f;
        public float idleRpm = 1400f;
        public int gearCount = 6;
        public float dirtGripMultiplier = 0.72f;
        public string prefabResourcePath;
        public string audioPrefix;
    }

    public static class MotorcycleCatalog
    {
        public static MotorcycleSpec CreateRuntimeSpec(MotorcycleId id)
        {
            var spec = ScriptableObject.CreateInstance<MotorcycleSpec>();
            spec.id = id;
            switch (id)
            {
                case MotorcycleId.AfricaTwin:
                    spec.displayName = "Honda Africa Twin 1100";
                    spec.categoryLabel = "Big Trail / Aventura";
                    spec.descriptionPtBr = "Bicampeã das trilhas e morros brasileiros. Suspensão longa para asfalto esburacado, terra e vielas da favela.";
                    spec.engineCc = 1084;
                    spec.horsePower = 102f;
                    spec.maxSpeedKmh = 208f;
                    spec.massKg = 226f;
                    spec.peakTorqueNm = 105f;
                    spec.engineForceN = 3250f;
                    spec.brakeForceN = 4200f;
                    spec.maxSteerAngle = 34f;
                    spec.maxLeanAngle = 40f;
                    spec.wheelieTorqueN = 2350f;
                    spec.wheelieTargetAngle = 45f;
                    spec.suspensionTravel = 0.22f;
                    spec.suspensionSpring = 29500f;
                    spec.suspensionDamper = 3400f;
                    spec.maxRpm = 8500f;
                    spec.idleRpm = 1250f;
                    spec.gearCount = 6;
                    spec.dirtGripMultiplier = 0.96f;
                    spec.prefabResourcePath = "Vehicles/AfricaTwin";
                    spec.audioPrefix = "AfricaTwin";
                    break;

                case MotorcycleId.BMW_S1000:
                    spec.displayName = "BMW S1000RR";
                    spec.categoryLabel = "Superesportiva 1000cc";
                    spec.descriptionPtBr = "Fera de 4 cilindros em linha com corte de giro ensurdecedor, aceleração explosiva e resposta cirúrgica nas avenidas.";
                    spec.engineCc = 999;
                    spec.horsePower = 207f;
                    spec.maxSpeedKmh = 299f;
                    spec.massKg = 197f;
                    spec.peakTorqueNm = 113f;
                    spec.engineForceN = 4350f;
                    spec.brakeForceN = 4900f;
                    spec.maxSteerAngle = 27f;
                    spec.maxLeanAngle = 47f;
                    spec.wheelieTorqueN = 2500f;
                    spec.wheelieTargetAngle = 43f;
                    spec.suspensionTravel = 0.12f;
                    spec.suspensionSpring = 36000f;
                    spec.suspensionDamper = 4100f;
                    spec.maxRpm = 14500f;
                    spec.idleRpm = 1550f;
                    spec.gearCount = 6;
                    spec.dirtGripMultiplier = 0.62f;
                    spec.prefabResourcePath = "Vehicles/BMW_S1000";
                    spec.audioPrefix = "BMW_S1000";
                    break;

                case MotorcycleId.Hornet600:
                    spec.displayName = "Honda CB 600F Hornet";
                    spec.categoryLabel = "Naked 4 Cilindros";
                    spec.descriptionPtBr = "A lenda dos rolês brasileiros. Ronco icônico de 4 cilindros, agilidade absurda nos becos e facilidade no grau.";
                    spec.engineCc = 599;
                    spec.horsePower = 102f;
                    spec.maxSpeedKmh = 238f;
                    spec.massKg = 198f;
                    spec.peakTorqueNm = 64f;
                    spec.engineForceN = 3350f;
                    spec.brakeForceN = 4300f;
                    spec.maxSteerAngle = 32f;
                    spec.maxLeanAngle = 44f;
                    spec.wheelieTorqueN = 2450f;
                    spec.wheelieTargetAngle = 48f;
                    spec.suspensionTravel = 0.14f;
                    spec.suspensionSpring = 31000f;
                    spec.suspensionDamper = 3500f;
                    spec.maxRpm = 13500f;
                    spec.idleRpm = 1450f;
                    spec.gearCount = 6;
                    spec.dirtGripMultiplier = 0.74f;
                    spec.prefabResourcePath = "Vehicles/Hornet600";
                    spec.audioPrefix = "Hornet600";
                    break;

                case MotorcycleId.Motorizada:
                    spec.displayName = "Bike Motorizada 80cc 2T";
                    spec.categoryLabel = "Motorizada 2 Tempos";
                    spec.descriptionPtBr = "Leve, arisca e rainha do grau de rua! Passa por qualquer viela estreita e empina até parada.";
                    spec.engineCc = 80;
                    spec.horsePower = 4.5f;
                    spec.maxSpeedKmh = 68f;
                    spec.massKg = 42f;
                    spec.peakTorqueNm = 6.2f;
                    spec.engineForceN = 980f;
                    spec.brakeForceN = 1450f;
                    spec.maxSteerAngle = 40f;
                    spec.maxLeanAngle = 38f;
                    spec.wheelieTorqueN = 1150f;
                    spec.wheelieTargetAngle = 52f;
                    spec.suspensionTravel = 0.10f;
                    spec.suspensionSpring = 11000f;
                    spec.suspensionDamper = 1400f;
                    spec.maxRpm = 8800f;
                    spec.idleRpm = 1800f;
                    spec.gearCount = 1;
                    spec.dirtGripMultiplier = 0.85f;
                    spec.prefabResourcePath = "Vehicles/Motorizada";
                    spec.audioPrefix = "Motorizada";
                    break;

                case MotorcycleId.Mobilete:
                default:
                    spec.displayName = "Mobilete Clássica 50cc 2T";
                    spec.categoryLabel = "Ciclomotor 2 Tempos";
                    spec.descriptionPtBr = "Clássica das quebradas! Estalo inconfundível de 2 tempos, leveza extrema e manobrabilidade imbatível nos becos.";
                    spec.engineCc = 50;
                    spec.horsePower = 2.8f;
                    spec.maxSpeedKmh = 58f;
                    spec.massKg = 52f;
                    spec.peakTorqueNm = 4.5f;
                    spec.engineForceN = 880f;
                    spec.brakeForceN = 1550f;
                    spec.maxSteerAngle = 40f;
                    spec.maxLeanAngle = 36f;
                    spec.wheelieTorqueN = 1180f;
                    spec.wheelieTargetAngle = 50f;
                    spec.suspensionTravel = 0.11f;
                    spec.suspensionSpring = 12500f;
                    spec.suspensionDamper = 1550f;
                    spec.maxRpm = 8200f;
                    spec.idleRpm = 1750f;
                    spec.gearCount = 1;
                    spec.dirtGripMultiplier = 0.82f;
                    spec.prefabResourcePath = "Vehicles/Mobilete";
                    spec.audioPrefix = "Mobilete";
                    break;
            }
            return spec;
        }
    }
}
