using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(Button), typeof(Image))]
public class PlayButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    ISelectHandler, IDeselectHandler
{
    [SerializeField] private string gameScene = "VerticalSliceScene";
    [SerializeField] private Animator titleAnimator;
    [SerializeField] private Sprite normalSprite;
    [SerializeField] private Sprite[] colourInFrames;
    [SerializeField] private Sprite[] hoverFrames;
    [SerializeField] private Sprite[] clickFadeFrames;

    private Button button;
    private Image image;
    private Coroutine animationRoutine;
    private bool pointerOver;
    private bool selected;
    private bool clicked;

    private void Awake()
    {
        button = GetComponent<Button>();
        image = GetComponent<Image>();
        image.sprite = normalSprite;
        image.enabled = false;
        button.interactable = false;
        button.onClick.AddListener(Play);
    }

    private IEnumerator Start()
    {
        // Wait for the non-looping title writing animation to finish.
        while (titleAnimator != null && titleAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
            yield return null;

        yield return new WaitForSecondsRealtime(1f);
        image.enabled = true;
        button.interactable = true;
        UpdateHover();
    }

    private void OnDestroy()
    {
        button.onClick.RemoveListener(Play);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        pointerOver = true;
        UpdateHover();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        pointerOver = false;
        UpdateHover();
    }

    public void OnSelect(BaseEventData eventData)
    {
        selected = true;
        UpdateHover();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        selected = false;
        UpdateHover();
    }

    private void UpdateHover()
    {
        if (clicked || !button.interactable)
            return;

        if (pointerOver || selected)
        {
            if (animationRoutine == null)
                animationRoutine = StartCoroutine(HoverAnimation());
        }
        else
        {
            if (animationRoutine != null)
                StopCoroutine(animationRoutine);

            animationRoutine = null;
            image.sprite = normalSprite;
        }
    }

    private IEnumerator HoverAnimation()
    {
        foreach (Sprite frame in colourInFrames)
        {
            image.sprite = frame;
            yield return new WaitForSecondsRealtime(0.045f);
        }

        while (true)
        {
            foreach (Sprite frame in hoverFrames)
            {
                image.sprite = frame;
                yield return new WaitForSecondsRealtime(0.09f);
            }
        }
    }

    private void Play()
    {
        if (clicked || !button.interactable)
            return;

        clicked = true;
        button.interactable = false;

        if (animationRoutine != null)
            StopCoroutine(animationRoutine);

        animationRoutine = StartCoroutine(ClickAnimation());
    }

    private IEnumerator ClickAnimation()
    {
        foreach (Sprite frame in clickFadeFrames)
        {
            image.sprite = frame;
            yield return new WaitForSecondsRealtime(0.05f);
        }

        SceneManager.LoadScene(gameScene);
    }
}
