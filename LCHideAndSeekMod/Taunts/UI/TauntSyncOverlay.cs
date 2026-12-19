using System.Collections;
using GameNetcodeStuff;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LCHideAndSeekMod.Taunts
{
    public class TauntSyncOverlay : MonoBehaviour
    {
        public static TauntSyncOverlay Instance { get; private set; }

        private GameObject canvasObject;
        private GameObject canvasTextObject;
        private Text canvasText;
        private PlayerControllerB ownerPlayer;
        private CanvasGroup canvasGroup;
        private float fadeDuration = 0.25f;

        private Coroutine _fadeRoutine;

        private void Awake()
        {
            BuildUI();
            
            Instance = this;
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }
        
        public void Show(string richTextMessage)
        {
            canvasText.text = richTextMessage;
            
            if (canvasGroup.alpha < 1f)
            {
                StartFade(1f);
            }
        }
        
        public void Hide(float delay = 0f)
        {
            StartFade(0f, delay);
        }

        private void BuildUI()
        {
            this.canvasObject = new GameObject("SyncOverlay");
            this.canvasObject.transform.SetParent(base.transform, false);

            Canvas canvasText = this.canvasObject.AddComponent<Canvas>();
            canvasText.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasText.sortingOrder = 999;
            CanvasScaler scaler = this.canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGroup = this.canvasObject.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
            this.canvasTextObject = new GameObject("SyncOverlayText");
            this.canvasTextObject.transform.SetParent(this.canvasObject.transform, false);

            Text text = this.canvasTextObject.AddComponent<Text>();
            this.canvasText = text;
            text.text = "";
            text.font = ModBase.ModFont != null ? ModBase.ModFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.alignment = TextAnchor.LowerRight;
            text.fontSize = 22;
            text.color = Color.white;
            text.supportRichText = true;
            text.raycastTarget = false;
            
            RectTransform rect = text.rectTransform;
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.sizeDelta = new Vector2(600f, 200f);
            rect.anchoredPosition = new Vector2(-20f, 20f);

            this.ownerPlayer = GameNetworkManager.Instance.localPlayerController;
        }

        private void StartFade(float targetAlpha, float delay = 0f)
        {
            if (_fadeRoutine != null)
            {
                StopCoroutine(_fadeRoutine);
            }
            _fadeRoutine = StartCoroutine(FadeRoutine(targetAlpha, delay));
        }

        private IEnumerator FadeRoutine(float targetAlpha, float delay)
        {
            if (delay > 0f)
            {
                yield return new WaitForSecondsRealtime(delay);
            }

            float startAlpha = canvasGroup.alpha;
            float elapsed = 0f;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / fadeDuration);
                yield return null;
            }

            canvasGroup.alpha = targetAlpha;
            _fadeRoutine = null;
        }
    }
}