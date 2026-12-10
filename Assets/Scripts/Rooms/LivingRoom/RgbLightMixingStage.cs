using TMPro;
using UnityEngine;

public class RgbLightMixingStage : MonoBehaviour
{
    [Header("RGB Spot Lights")]
    [SerializeField] private Light redSpotLight;
    [SerializeField] private Light greenSpotLight;
    [SerializeField] private Light blueSpotLight;

    [Header("Interactive Toggle Buttons")]
    [SerializeField] private LivingRoomLabButton redButton;
    [SerializeField] private LivingRoomLabButton greenButton;
    [SerializeField] private LivingRoomLabButton blueButton;

    [Header("Readout")]
    [SerializeField] private TMP_Text formulaReadoutText;

    private bool redOn = true;
    private bool greenOn = true;
    private bool blueOn = true;

    public bool RedOn => redOn;
    public bool GreenOn => greenOn;
    public bool BlueOn => blueOn;

    private void OnEnable()
    {
        if (redButton != null) redButton.OnPressed += ToggleRed;
        if (greenButton != null) greenButton.OnPressed += ToggleGreen;
        if (blueButton != null) blueButton.OnPressed += ToggleBlue;
        WeatherAndParticleManager.OnZoneTransition += HandleZoneTransition;
    }

    private void OnDisable()
    {
        if (redButton != null) redButton.OnPressed -= ToggleRed;
        if (greenButton != null) greenButton.OnPressed -= ToggleGreen;
        if (blueButton != null) blueButton.OnPressed -= ToggleBlue;
        WeatherAndParticleManager.OnZoneTransition -= HandleZoneTransition;
    }

    private void Start()
    {
        ResetToDefault();
    }

    public void ToggleRed() => SetChannels(!redOn, greenOn, blueOn);
    public void ToggleGreen() => SetChannels(redOn, !greenOn, blueOn);
    public void ToggleBlue() => SetChannels(redOn, greenOn, !blueOn);

    public void SetChannels(bool r, bool g, bool b)
    {
        redOn = r;
        greenOn = g;
        blueOn = b;

        if (redSpotLight != null) redSpotLight.enabled = redOn;
        if (greenSpotLight != null) greenSpotLight.enabled = greenOn;
        if (blueSpotLight != null) blueSpotLight.enabled = blueOn;

        UpdateButtonsAndFormula();
    }

    public void ResetToDefault()
    {
        SetChannels(true, true, true);
    }

    private void UpdateButtonsAndFormula()
    {
        if (redButton != null)
        {
            redButton.SetVisualState(
                redOn ? "<b>RED: ON</b>" : "<b>RED: OFF</b>",
                redOn ? "[E] Turn OFF Red Spot Light" : "[E] Turn ON Red Spot Light",
                redOn ? new Color(0.95f, 0.14f, 0.14f) : new Color(0.28f, 0.16f, 0.16f)
            );
        }

        if (greenButton != null)
        {
            greenButton.SetVisualState(
                greenOn ? "<b>GREEN: ON</b>" : "<b>GREEN: OFF</b>",
                greenOn ? "[E] Turn OFF Green Spot Light" : "[E] Turn ON Green Spot Light",
                greenOn ? new Color(0.14f, 0.90f, 0.25f) : new Color(0.16f, 0.28f, 0.18f)
            );
        }

        if (blueButton != null)
        {
            blueButton.SetVisualState(
                blueOn ? "<b>BLUE: ON</b>" : "<b>BLUE: OFF</b>",
                blueOn ? "[E] Turn OFF Blue Spot Light" : "[E] Turn ON Blue Spot Light",
                blueOn ? new Color(0.16f, 0.42f, 0.98f) : new Color(0.16f, 0.20f, 0.32f)
            );
        }

        if (formulaReadoutText != null)
        {
            string formula = GetAdditiveFormula(redOn, greenOn, blueOn, out string resultHex, out string shadowNote);
            formulaReadoutText.text =
                $"<b>RGB ADDITIVE LIGHT MIXING</b>\n" +
                $"<color={resultHex}><b>{formula}</b></color>\n" +
                $"<size=76%>{shadowNote}</size>";
        }
    }

    public static string GetAdditiveFormula(bool r, bool g, bool b, out string hex, out string shadowNote)
    {
        if (r && g && b) { hex = "#FFFFFF"; shadowNote = "Shadows: Cyan, Magenta & Yellow"; return "R + G + B = WHITE"; }
        if (r && g)      { hex = "#FACC15"; shadowNote = "Shadows: Red & Green edges";      return "R + G = YELLOW"; }
        if (r && b)      { hex = "#E879F9"; shadowNote = "Shadows: Red & Blue edges";       return "R + B = MAGENTA"; }
        if (g && b)      { hex = "#22D3EE"; shadowNote = "Shadows: Green & Blue edges";     return "G + B = CYAN"; }
        if (r)           { hex = "#F87171"; shadowNote = "Single primary channel (Red)";    return "R = RED"; }
        if (g)           { hex = "#4ADE80"; shadowNote = "Single primary channel (Green)";  return "G = GREEN"; }
        if (b)           { hex = "#60A5FA"; shadowNote = "Single primary channel (Blue)";   return "B = BLUE"; }
        hex = "#94A3B8"; shadowNote = "All RGB spotlights off"; return "0 + 0 + 0 = BLACK";
    }

    private void HandleZoneTransition(string previousZone, string newZone)
    {
        if (previousZone == "Living Room" && newZone != "Living Room")
        {
            ResetToDefault();
        }
    }
}
