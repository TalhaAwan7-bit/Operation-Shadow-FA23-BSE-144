using System.Collections;
using UnityEngine;

public sealed class ShadowCostumeGrounding : MonoBehaviour
{
    private IEnumerator Start()
    {
        // Legacy costume rigs settle their skinning when the Animator first evaluates.
        yield return null;
        if (transform.parent != null)
            ShadowAnimation.GroundSkinnedCostume(transform, transform.parent.position.y);
    }
}
