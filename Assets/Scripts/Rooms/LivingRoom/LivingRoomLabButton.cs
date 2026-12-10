using System;
using TMPro;
using UnityEngine;

public class LivingRoomLabButton : MonoBehaviour, IInteractable
{
    [SerializeField] private string promptPrefix = "[E] Toggle";
    [SerializeField] private Transform buttonCap;
    [SerializeField] private TMP_Text buttonLabelText;
    [SerializeField] private Renderer capRenderer;

    public event Action OnPressed;

    private string dynamicPrompt;
    private Vector3 capRestPos;
    private float pressAnim;
    private MaterialPropertyBlock block;

    private void Awake()
    {
        block = new MaterialPropertyBlock();
        if (buttonCap != null) capRestPos = buttonCap.localPosition;
        dynamicPrompt = promptPrefix;
    }

    private void Update()
    {
        if (pressAnim > 0f && buttonCap != null)
        {
            pressAnim = Mathf.MoveTowards(pressAnim, 0f, Time.deltaTime * 4f);
            buttonCap.localPosition = capRestPos + new Vector3(0f, 0f, pressAnim * 0.04f);
        }
    }

    public void Interact()
    {
        pressAnim = 1f;
        OnPressed?.Invoke();
    }

    public string GetPromptText()
    {
        return string.IsNullOrEmpty(dynamicPrompt) ? promptPrefix : dynamicPrompt;
    }

    public void SetVisualState(string buttonText, string prompt, Color capColor)
    {
        dynamicPrompt = prompt;
        if (buttonLabelText != null) buttonLabelText.text = buttonText;
        if (capRenderer != null && block != null)
        {
            capRenderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", capColor);
            block.SetColor("_EmissionColor", capColor * 1.15f);
            capRenderer.SetPropertyBlock(block);
        }
    }
}
