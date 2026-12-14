using MoreMountains.Feedbacks;
using MoreMountains.Tools;
using TMPro;
using UnityEngine;

/// <summary>
/// Variante de MMFloatingText de Feel compatible directamente con TextMeshPro en cualquier configuración de ensamblados.
/// </summary>
public class LudoFloatingTextTMP : MMFloatingText
{
    public TextMeshPro TargetTextMeshPro;

    protected override void Initialization()
    {
        base.Initialization();
        if (TargetTextMeshPro != null)
        {
            _initialTextColor = TargetTextMeshPro.color;
        }
    }

    public override void SetText(string newValue)
    {
        if (TargetTextMeshPro != null)
        {
            TargetTextMeshPro.text = newValue;
        }
    }

    public override void SetColor(Color newColor)
    {
        if (TargetTextMeshPro != null)
        {
            TargetTextMeshPro.color = newColor;
        }
    }

    public override void SetOpacity(float newOpacity)
    {
        if (TargetTextMeshPro != null)
        {
            _newColor = TargetTextMeshPro.color;
            _newColor.a = newOpacity;
            TargetTextMeshPro.color = _newColor;
        }
    }
}

/// <summary>
/// Fábrica de feedbacks de Feel (MMF_Player) para LudoGoblin.
/// Permite asignar MMF_Player personalizados desde el Inspector o crearlos automáticamente en runtime.
/// </summary>
public static class FeelFeedbackFactory
{
    public const int EnemyDamageFloatingTextChannel = 1;
    public const int PlayerDamageFloatingTextChannel = 2;

    public static void EnsureSceneManagersExist()
    {
        if (Object.FindFirstObjectByType<MMTimeManager>() == null)
        {
            GameObject timeMgr = new GameObject("MMTimeManager");
            timeMgr.AddComponent<MMTimeManager>();
        }

        Camera mainCam = Camera.main;
        if (mainCam != null && mainCam.GetComponent<MMCameraShaker>() == null)
        {
            mainCam.gameObject.AddComponent<MMCameraShaker>();
        }
    }

    public static void EnsureFloatingTextSpawnersExist()
    {
        EnsureSceneManagersExist();

        bool hasEnemySpawner = false;
        bool hasPlayerSpawner = false;

        MMFloatingTextSpawner[] existingSpawners = Object.FindObjectsByType<MMFloatingTextSpawner>(FindObjectsSortMode.None);
        if (existingSpawners != null)
        {
            foreach (MMFloatingTextSpawner sp in existingSpawners)
            {
                if (sp == null || sp.ChannelMode != MMChannelModes.Int) continue;
                if (sp.Channel == EnemyDamageFloatingTextChannel) hasEnemySpawner = true;
                if (sp.Channel == PlayerDamageFloatingTextChannel) hasPlayerSpawner = true;
            }
        }

        if (!hasEnemySpawner)
        {
            CreateDamageFloatingTextSpawner(
                "Feel_EnemyDamageTextSpawner",
                EnemyDamageFloatingTextChannel,
                new Color(1f, 0.94f, 0.38f, 1f),
                new Color(1f, 0.45f, 0.12f, 1f));
        }

        if (!hasPlayerSpawner)
        {
            CreateDamageFloatingTextSpawner(
                "Feel_PlayerDamageTextSpawner",
                PlayerDamageFloatingTextChannel,
                new Color(1f, 0.42f, 0.48f, 1f),
                new Color(0.92f, 0.10f, 0.18f, 1f));
        }
    }

    private static MMFloatingTextSpawner CreateDamageFloatingTextSpawner(
        string spawnerName,
        int channel,
        Color startColor,
        Color endColor)
    {
        // Se crea inactivo para asignar el prefab de MMFloatingText antes de que Awake() inicialice el pool de Feel
        GameObject spawnerObj = new GameObject(spawnerName);
        spawnerObj.SetActive(false);

        MMFloatingText template = CreateFloatingTextTemplate(spawnerObj.transform, $"{spawnerName}_Template", startColor);

        MMFloatingTextSpawner spawner = spawnerObj.AddComponent<MMFloatingTextSpawner>();
        spawner.ChannelMode = MMChannelModes.Int;
        spawner.Channel = channel;
        spawner.CanSpawn = true;
        spawner.PoolerMode = MMFloatingTextSpawner.PoolerModes.Simple;
        spawner.PooledSimpleMMFloatingText = template;
        spawner.PoolSize = 16;
        spawner.NestWaitingPool = true;
        spawner.MutualizeWaitingPools = false;
        spawner.PoolCanExpand = true;

        spawner.Lifetime = new Vector2(0.90f, 1.05f);
        spawner.SpawnOffsetMin = new Vector3(-0.24f, 1.35f, 0f);
        spawner.SpawnOffsetMax = new Vector3(0.24f, 1.65f, 0f);

        spawner.AnimateMovement = true;
        spawner.AnimateX = true;
        spawner.RemapXZero = Vector2.zero;
        spawner.RemapXOne = new Vector2(-0.45f, 0.45f);
        spawner.AnimateXCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

        spawner.AnimateY = true;
        spawner.RemapYZero = Vector2.zero;
        spawner.RemapYOne = new Vector2(1.15f, 1.45f);
        spawner.AnimateYCurve = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 2.4f),
            new Keyframe(0.45f, 0.78f, 0.9f, 0.9f),
            new Keyframe(1f, 1f, 0.2f, 0f));

        spawner.AnimateZ = false;
        spawner.AlignmentMode = MMFloatingTextSpawner.AlignmentModes.Fixed;
        spawner.FixedAlignment = Vector3.up;
        spawner.AlwaysFaceCamera = false;

        spawner.AnimateScale = true;
        spawner.RemapScaleZero = Vector2.zero;
        spawner.RemapScaleOne = new Vector2(1f, 1.08f);
        spawner.AnimateScaleCurve = new AnimationCurve(
            new Keyframe(0f, 0.45f),
            new Keyframe(0.16f, 1.30f),
            new Keyframe(0.32f, 1.00f),
            new Keyframe(0.82f, 1.00f),
            new Keyframe(1f, 0.70f));

        Gradient grad = new Gradient();
        grad.SetKeys(
            new[]
            {
                new GradientColorKey(startColor, 0f),
                new GradientColorKey(Color.Lerp(startColor, endColor, 0.55f), 0.45f),
                new GradientColorKey(endColor, 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 0.75f),
                new GradientAlphaKey(0f, 1f)
            });
        spawner.AnimateColor = true;
        spawner.AnimateColorGradient = grad;

        spawner.AnimateOpacity = true;
        spawner.RemapOpacityZero = Vector2.zero;
        spawner.RemapOpacityOne = Vector2.one;
        spawner.AnimateOpacityCurve = new AnimationCurve(
            new Keyframe(0f, 0.25f),
            new Keyframe(0.10f, 1f),
            new Keyframe(0.75f, 1f),
            new Keyframe(1f, 0f));

        // Evitamos que el valor de daño usado como Intensity escale el tamaño o duración por encima de lo normal
        spawner.IntensityImpactsLifetime = false;
        spawner.IntensityImpactsMovement = false;
        spawner.IntensityImpactsScale = false;

        spawnerObj.SetActive(true);
        return spawner;
    }

    private static MMFloatingText CreateFloatingTextTemplate(Transform parent, string templateName, Color baseColor)
    {
        GameObject rootObj = new GameObject(templateName);
        rootObj.SetActive(false);
        rootObj.transform.SetParent(parent, false);

        MMPoolableObject poolable = rootObj.AddComponent<MMPoolableObject>();
        poolable.BoundsBasedOn = MMObjectBounds.WaysToDetermineBounds.Undefined;
        poolable.LifeTime = 0f;
        LudoFloatingTextTMP floatingText = rootObj.AddComponent<LudoFloatingTextTMP>();

        GameObject movingContainer = new GameObject("MovingContainer");
        movingContainer.transform.SetParent(rootObj.transform, false);

        GameObject billboardObj = new GameObject("Billboard");
        billboardObj.transform.SetParent(movingContainer.transform, false);

        GameObject textObj = new GameObject("DamageTextTMP");
        textObj.transform.SetParent(billboardObj.transform, false);

        TextMeshPro tmp = textObj.AddComponent<TextMeshPro>();
        if (TMP_Settings.defaultFontAsset != null)
        {
            tmp.font = TMP_Settings.defaultFontAsset;
        }
        tmp.text = "0";
        tmp.fontSize = 8.2f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.color = baseColor;
        tmp.outlineWidth = 0.28f;
        tmp.outlineColor = new Color32(14, 8, 20, 255);

        if (tmp.TryGetComponent(out RectTransform tmpRt))
        {
            tmpRt.sizeDelta = new Vector2(8f, 3f);
        }

        if (textObj.TryGetComponent(out MeshRenderer mr))
        {
            mr.sortingOrder = 500;
        }

        floatingText.MovingPart = movingContainer.transform;
        floatingText.Billboard = billboardObj.transform;
        floatingText.TargetTextMeshPro = tmp;

        return floatingText;
    }

    public static MMF_Player CreateFloatingDamagePlayer(GameObject owner, bool isPlayerTarget, string playerName = "Feel_FloatingDamage")
    {
        if (owner == null) return null;
        EnsureFloatingTextSpawnersExist();

        GameObject host = new GameObject(playerName);
        host.transform.SetParent(owner.transform, false);
        MMF_Player player = host.AddComponent<MMF_Player>();

        MMF_FloatingText floatingTextFb = new MMF_FloatingText
        {
            Label = isPlayerTarget ? "Player Floating Damage" : "Enemy Floating Damage",
            ChannelMode = MMChannelModes.Int,
            Channel = isPlayerTarget ? PlayerDamageFloatingTextChannel : EnemyDamageFloatingTextChannel,
            PositionMode = MMF_FloatingText.PositionModes.PlayPosition,
            UseIntensityAsValue = true,
            RoundingMethod = MMF_FloatingText.RoundingMethods.Round,
            Intensity = 1f,
            Direction = Vector3.zero
        };

        player.AddFeedback(floatingTextFb);
        player.Initialization();
        return player;
    }

    public static MMF_Player CreatePunchScalePlayer(GameObject owner, Transform target, float peakScale = 1.22f, float duration = 0.2f, string playerName = "Feel_PunchScale")
    {
        if (owner == null || target == null) return null;

        GameObject host = new GameObject(playerName);
        host.transform.SetParent(owner.transform, false);
        MMF_Player player = host.AddComponent<MMF_Player>();

        float baseScaleX = Mathf.Abs(target.localScale.x) > 0.01f ? target.localScale.x : 1f;
        float baseScaleY = Mathf.Abs(target.localScale.y) > 0.01f ? target.localScale.y : 1f;
        float baseScale = Mathf.Max(baseScaleX, baseScaleY);

        MMF_Scale scaleFb = new MMF_Scale
        {
            AnimateScaleTarget = target,
            Mode = MMF_Scale.Modes.Absolute,
            AnimateScaleDuration = duration,
            RemapCurveZero = baseScale,
            RemapCurveOne = baseScale * peakScale,
            UniformScaling = true,
            AllowAdditivePlays = true
        };

        player.AddFeedback(scaleFb);
        player.Initialization();
        return player;
    }

    public static MMF_Player CreateSquashStretchPlayer(GameObject owner, Transform target, float peakScale = 1.22f, float duration = 0.22f, string playerName = "Feel_SquashStretch")
    {
        if (owner == null || target == null) return null;

        // Si el objeto tiene una escala personalizada en la escena, usamos PunchScale relativo a su escala base
        if (!Mathf.Approximately(target.localScale.x, 1f) || !Mathf.Approximately(target.localScale.y, 1f))
        {
            return CreatePunchScalePlayer(owner, target, peakScale, duration, playerName);
        }

        GameObject host = new GameObject(playerName);
        host.transform.SetParent(owner.transform, false);
        MMF_Player player = host.AddComponent<MMF_Player>();

        MMF_SquashAndStretch ssFb = new MMF_SquashAndStretch
        {
            SquashAndStretchTarget = target,
            Mode = MMF_SquashAndStretch.Modes.Absolute,
            Axis = MMF_SquashAndStretch.PossibleAxis.YtoX,
            AnimateScaleDuration = duration,
            RemapCurveZero = 1f,
            RemapCurveOne = peakScale,
            AllowAdditivePlays = true
        };

        player.AddFeedback(ssFb);
        player.Initialization();
        return player;
    }

    public static MMF_Player CreatePositionShakePlayer(GameObject owner, Transform target, float duration = 0.2f, float range = 10f, float speed = 35f, Vector3? direction = null, string playerName = "Feel_PosShake")
    {
        if (owner == null || target == null) return null;

        MMPositionShaker shaker = target.GetComponent<MMPositionShaker>();
        if (shaker == null) shaker = target.gameObject.AddComponent<MMPositionShaker>();

        GameObject host = new GameObject(playerName);
        host.transform.SetParent(owner.transform, false);
        MMF_Player player = host.AddComponent<MMF_Player>();

        MMF_PositionShake shakeFb = new MMF_PositionShake
        {
            TargetShaker = shaker,
            Duration = duration,
            ShakeRange = range,
            ShakeSpeed = speed,
            ShakeMainDirection = direction ?? Vector3.right
        };

        player.AddFeedback(shakeFb);
        player.Initialization();
        return player;
    }

    public static MMF_Player CreateRotationShakePlayer(GameObject owner, Transform target, float duration = 0.12f, float range = 18f, float speed = 40f, string playerName = "Feel_RotShake")
    {
        if (owner == null || target == null) return null;

        MMRotationShaker shaker = target.GetComponent<MMRotationShaker>();
        if (shaker == null) shaker = target.gameObject.AddComponent<MMRotationShaker>();

        GameObject host = new GameObject(playerName);
        host.transform.SetParent(owner.transform, false);
        MMF_Player player = host.AddComponent<MMF_Player>();

        MMF_RotationShake rotFb = new MMF_RotationShake
        {
            TargetShaker = shaker,
            Duration = duration,
            ShakeRange = range,
            ShakeSpeed = speed,
            ShakeMainDirection = Vector3.forward
        };

        player.AddFeedback(rotFb);
        player.Initialization();
        return player;
    }

    public static MMF_Player CreateCombatImpactPlayer(GameObject owner, Transform target, float camAmplitude = 0.16f, float camDuration = 0.14f, float freezeDuration = 0f, float posShakeRange = 0.25f, string playerName = "Feel_Impact")
    {
        if (owner == null) return null;
        EnsureSceneManagersExist();

        GameObject host = new GameObject(playerName);
        host.transform.SetParent(owner.transform, false);
        MMF_Player player = host.AddComponent<MMF_Player>();

        if (camAmplitude > 0f && camDuration > 0f)
        {
            MMF_CameraShake camFb = new MMF_CameraShake
            {
                CameraShakeProperties = new MMCameraShakeProperties(camDuration, camAmplitude, 40f)
            };
            player.AddFeedback(camFb);
        }

        if (target != null && posShakeRange > 0f)
        {
            MMPositionShaker shaker = target.GetComponent<MMPositionShaker>();
            if (shaker == null) shaker = target.gameObject.AddComponent<MMPositionShaker>();
            MMF_PositionShake posFb = new MMF_PositionShake
            {
                TargetShaker = shaker,
                Duration = 0.18f,
                ShakeRange = posShakeRange,
                ShakeSpeed = 35f,
                ShakeMainDirection = Vector3.right
            };
            player.AddFeedback(posFb);
        }

        if (freezeDuration > 0f)
        {
            MMF_FreezeFrame freezeFb = new MMF_FreezeFrame
            {
                FreezeFrameDuration = freezeDuration
            };
            player.AddFeedback(freezeFb);
        }

        player.Initialization();
        return player;
    }
}
