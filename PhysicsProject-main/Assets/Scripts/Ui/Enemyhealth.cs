using UnityEngine;
using UnityEngine.UI;

public class EnemyHealth : MonoBehaviour
{
    [Header("Configurações de Vida")]
    public float maxHealth = 100f;
    public float currentHealth;

    [Header("Componente de UI")]
    public Image healthBarFill;

    private bool isDead;

    private void Start()
    {
        FindHealthBar("Enemy");
        currentHealth = maxHealth;
        UpdateHealthBar();
    }

    private void FindHealthBar(string tag)
    {
        if (healthBarFill != null)
        {
            return;
        }

        GameObject[] taggedObjects = GameObject.FindGameObjectsWithTag(tag);
        foreach (GameObject taggedObject in taggedObjects)
        {
            healthBarFill = taggedObject.GetComponent<Image>();
            if (healthBarFill != null)
            {
                return;
            }
        }

        Debug.LogWarning($"No health bar Image found with the '{tag}' tag.", this);
    }

    public void TakeDamage(float amount)
    {
        currentHealth -= amount;
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);

        UpdateHealthBar();

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    private void UpdateHealthBar()
    {
        if (healthBarFill != null)
        {
            healthBarFill.fillAmount = currentHealth / maxHealth;
        }
    }

    private void Die()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;
        StateGameplay.Instance.RegisterTankKill();
        Destroy(gameObject);
    }
}