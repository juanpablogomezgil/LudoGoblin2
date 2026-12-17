using System;
using System.Collections.Generic;
using UnityEngine;

public enum EnemyType
{
    Normal,
    Boss,
    Elite
}

public enum EnemyActionType
{
    Attack,
    Defend,
    Poison,
    AttackAndPoison,
    Buff,
    Debuff,
    ApplyStatus,
    AttackAndStatus
}

[Serializable]
public class EnemyAction
{
    public string actionName = "Ataque";
    public EnemyActionType actionType = EnemyActionType.Attack;
    [Tooltip("Valor numérico principal (ej. daño del ataque o cantidad de escudo)")]
    public int value = 6;
    [Tooltip("Cargas de veneno a aplicar si el tipo lo requiere")]
    public int poisonStacks = 0;
    [Tooltip("Efectos de estado secundarios (Debilidad, Vulnerabilidad, etc.)")]
    public List<StatusEffect> statusEffects = new List<StatusEffect>();
    [Range(1, 100)]
    public int weight = 50;
    [Tooltip("Trigger de animación en el Animator de SPUM")]
    public string animationTrigger = "2_Attack";
    [TextArea(1, 2)]
    public string description = "";
}

[CreateAssetMenu(fileName = "NewEnemy", menuName = "LudoGoblin/EnemySO")]
public class EnemySO : ScriptableObject
{
    [Header("Identificación")]
    public string enemyName = "Goblin";
    public EnemyType enemyType = EnemyType.Normal;

    [Header("Estadísticas de Combate")]
    public int maxHealth = 25;
    public int baseShield = 0;

    [Header("Movimientos / Habilidades")]
    public List<EnemyAction> moves = new List<EnemyAction>();

    [Header("Prefab Visual SPUM")]
    [Tooltip("Prefab del personaje SPUM que se instanciará en el combate")]
    public GameObject SPUM;

    /// <summary>
    /// Selecciona una acción al azar de la lista basada en los pesos configurados.
    /// </summary>
    public EnemyAction ChooseAction()
    {
        if (moves == null || moves.Count == 0) return null;

        int totalWeight = 0;
        for (int i = 0; i < moves.Count; i++)
        {
            totalWeight += Mathf.Max(1, moves[i].weight);
        }

        int roll = UnityEngine.Random.Range(0, totalWeight);
        int current = 0;
        for (int i = 0; i < moves.Count; i++)
        {
            current += Mathf.Max(1, moves[i].weight);
            if (roll < current)
            {
                return moves[i];
            }
        }

        return moves[0];
    }
}
