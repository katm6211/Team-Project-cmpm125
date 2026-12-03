using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class CreditsScreen : MonoBehaviour
{
    [SerializeField] TMP_Text creditsText;
    [SerializeField] float scrollSpeed = 80f;    
    [SerializeField] float skipLockSeconds = 0.3f;  

    [TextArea(8, 30)]
    [SerializeField] string credits = "";

    public event Action Finished;

    RectTransform textRect;
    float endY;
    float shownFor;
    bool finished;

    void OnEnable()
    {
        finished = false;
        shownFor = 0f;
        if (creditsText == null) { Debug.LogError("CreditsScreen: no text assigned.", this); return; }
        if (!string.IsNullOrEmpty(credits)) creditsText.text = credits;

        Canvas.ForceUpdateCanvases();   

        textRect = creditsText.rectTransform;
        textRect.anchorMin = textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.pivot = new Vector2(0.5f, 1f);   

        float height = creditsText.GetPreferredValues(creditsText.text, textRect.rect.width, 0f).y;
        textRect.sizeDelta = new Vector2(textRect.sizeDelta.x, height);

        float half = ((RectTransform)transform).rect.height / 2f;
        textRect.anchoredPosition = new Vector2(0f, -half);   
        endY = half + height;                                  
    }

    void Update()
    {
        if (finished || textRect == null) return;

        shownFor += Time.unscaledDeltaTime;   
        textRect.anchoredPosition += Vector2.up * (scrollSpeed * Time.unscaledDeltaTime);

        if (textRect.anchoredPosition.y >= endY || (shownFor > skipLockSeconds && SkipPressed()))
        {
            finished = true;
            Finished?.Invoke();
        }
    }

    static bool SkipPressed()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        return (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame ||
                                     keyboard.spaceKey.wasPressedThisFrame ||
                                     keyboard.enterKey.wasPressedThisFrame))
            || (mouse != null && mouse.leftButton.wasPressedThisFrame);
    }
}