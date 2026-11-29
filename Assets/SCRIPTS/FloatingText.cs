using UnityEngine;
using TMPro;

[RequireComponent(typeof(TextMeshPro))]
public class FloatingText : MonoBehaviour
{
    [SerializeField] private float floatSpeed = 1.5f;
    [SerializeField] private float duration = 0.75f;

    private TextMeshPro tmpText;
    private Color startColor;
    private float timer = 0f;

    private void Awake()
    {
        tmpText = GetComponent<TextMeshPro>();
    }

    public void Setup(string message, Color color)
    {
        if (tmpText == null) tmpText = GetComponent<TextMeshPro>();
        tmpText.text = message;
        tmpText.color = color;
        startColor = color;
    }

    private void Update()
    {
        transform.position += Vector3.up * floatSpeed * Time.deltaTime;
        timer += Time.deltaTime;

        float alpha = Mathf.Lerp(1f, 0f, timer / duration);
        if (tmpText != null)
        {
            tmpText.color = new Color(startColor.r, startColor.g, startColor.b, alpha);
        }

        if (timer >= duration)
        {
            Destroy(gameObject);
        }
    }
}