using MoreMountains.Feedbacks;
using MoreMountains.Tools;
using UnityEngine;

/// <summary>
/// Fábrica de feedbacks de Feel (MMF_Player) para LudoGoblin.
/// Permite asignar MMF_Player personalizados desde el Inspector o crearlos automáticamente en runtime.
/// </summary>
public static class FeelFeedbackFactory
{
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
