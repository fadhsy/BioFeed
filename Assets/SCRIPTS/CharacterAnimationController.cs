using UnityEngine;

public class CharacterAnimationController : MonoBehaviour
{
    public static CharacterAnimationController Instance { get; private set; }

    [SerializeField] private Animator characterAnimator;
    private static readonly int IsInteractingHash = Animator.StringToHash("isInteracting");

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        if (characterAnimator == null)
            characterAnimator = GetComponent<Animator>();
    }

    public void SetInteracting(bool isInteracting)
    {
        if (characterAnimator != null)
        {
            characterAnimator.SetBool(IsInteractingHash, isInteracting);
        }
    }
}