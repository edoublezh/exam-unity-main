using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/*
录屏路径：`Assets/Q2/CandyCrush.MP4`

请仔细观察根目录中提供的知名消除游戏 Candy Crush 录屏中，选关界面对话框 Play 按钮的动画效果，请复刻这一效果，使用代码实现或者 Animation 均可，动画包括：
1. 按钮出现
2. 按钮按下
3. 按钮弹起
*/

public class Q2 : MonoBehaviour
{
    [SerializeField]
    private Button button = null;

    private RectTransform btnTransform;
    private Image btnImage;
    private Color originalColor;
    private Coroutine currentAnim;
    private Coroutine idleAnim;

    private void Awake()
    {
        btnTransform = button.GetComponent<RectTransform>();
        btnImage = button.GetComponent<Image>();
        if (btnImage != null)
            originalColor = btnImage.color;
    }

    // scale 0→1 弹性放大 + 左右摇摆，完成后自动进入拉伸循环
    public void OnShowBtnClick()
    {
        StopAllAnims();
        btnTransform.localScale = Vector3.zero;
        btnTransform.localEulerAngles = Vector3.zero;
        if (btnImage != null) btnImage.color = originalColor;
        currentAnim = StartCoroutine(ShowAnimation());
    }

    // 快速缩到 0.85x+ 颜色变暗  + 停止拉伸
    public void OnTouchDownBtnClick()
    {
        StopAllAnims();
        currentAnim = StartCoroutine(PressAnimation());
    }

    // 按钮弹起：恢复到 1，继续长宽轮流拉伸
    public void OnTouchUpBtnClick()
    {
        StopCurrentAnim();
        currentAnim = StartCoroutine(ReleaseAnimation());
    }

    // --- 动画实现 ---

    private IEnumerator ShowAnimation()
    {
        float duration = 0.5f;
        float elapsed = 0f;

        // 阶段 1：弹性放大 + 左右摇摆
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            float scale = EaseOutBack(t);
            btnTransform.localScale = new Vector3(scale, scale, 1f);

            float wobbleAngle = Mathf.Sin(t * Mathf.PI * 6f) * 12f * (1f - t);
            btnTransform.localEulerAngles = new Vector3(0, 0, wobbleAngle);

            yield return null;
        }

        btnTransform.localScale = Vector3.one;
        btnTransform.localEulerAngles = Vector3.zero;
        currentAnim = null;

        StartIdleAnimation();
    }

    private IEnumerator PressAnimation()
    {
        Vector3 startScale = btnTransform.localScale;
        Vector3 targetScale = new Vector3(0.85f, 0.85f, 1f);
        Color darkColor = originalColor * 0.7f;
        darkColor.a = originalColor.a;

        float duration = 0.1f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float et = EaseOutQuad(t);

            btnTransform.localScale = Vector3.Lerp(startScale, targetScale, et);

            if (btnImage != null)
                btnImage.color = Color.Lerp(originalColor, darkColor, et);

            yield return null;
        }

        btnTransform.localScale = targetScale;
        if (btnImage != null) btnImage.color = darkColor;
        currentAnim = null;
    }

    private IEnumerator ReleaseAnimation()
    {
        Vector3 startScale = btnTransform.localScale;
        Color startColor = btnImage != null ? btnImage.color : originalColor;

        float duration = 0.35f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float et = EaseOutBack(t);

            btnTransform.localScale = Vector3.LerpUnclamped(startScale, Vector3.one, et);

            if (btnImage != null)
                btnImage.color = Color.Lerp(startColor, originalColor, Mathf.Clamp01(t * 2f));

            yield return null;
        }

        btnTransform.localScale = Vector3.one;
        if (btnImage != null) btnImage.color = originalColor;
        currentAnim = null;

        StartIdleAnimation();
    }

    // 长宽轮流拉伸
    private IEnumerator IdleStretchAnimation()
    {
        float speed = 2.5f;      // 拉伸频率
        float stretchX = 0.06f;  // X 方向拉伸幅度
        float stretchY = 0.04f;  // Y 方向拉伸幅度

        float time = 0f;
        while (true)
        {
            time += Time.deltaTime * speed;

            float sx = 1f + Mathf.Sin(time) * stretchX;
            float sy = 1f + Mathf.Sin(time + Mathf.PI * 0.5f) * stretchY;

            btnTransform.localScale = new Vector3(sx, sy, 1f);
            yield return null;
        }
    }

    // --- 辅助方法 ---

    private void StartIdleAnimation()
    {
        StopIdleAnimation();
        idleAnim = StartCoroutine(IdleStretchAnimation());
    }

    private void StopIdleAnimation()
    {
        if (idleAnim != null)
        {
            StopCoroutine(idleAnim);
            idleAnim = null;
        }
    }

    private void StopCurrentAnim()
    {
        if (currentAnim != null)
        {
            StopCoroutine(currentAnim);
            currentAnim = null;
        }
    }

    private void StopAllAnims()
    {
        StopCurrentAnim();
        StopIdleAnimation();
    }


    // 弹性缓出：超过目标后回弹
    private float EaseOutBack(float t)
    {
        float overshoot = 1.7f;
        // 反转 t 实现 EaseOut 效果
        float r = t - 1f;
        return 1f + r * r * ((overshoot + 1f) * r + overshoot);
    }

    private float EaseOutQuad(float t)
    {
        return 1f - (1f - t) * (1f - t);
    }
}
