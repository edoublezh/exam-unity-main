using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/**
界面上有三个输入框，分别对应 X,Y,Z 的值，请实现 {@link Q1.onGenerateBtnClick} 函数，生成一个 10 × 10 的可控随机矩阵，并显示到界面上，矩阵要求如下：
1. {@link COLORS} 中预定义了 5 种颜色
2. 每个点可选 5 种颜色中的 1 种
3. 按照从左到右，从上到下的顺序，依次为每个点生成颜色，(0, 0)为左上⻆点，(9, 9)为右下⻆点，(0, 9)为右上⻆点
4. 点(0, 0)随机在 5 种颜色中选取
5. 其他各点的颜色计算规则如下，设目标点坐标为(m, n）：
    a. (m, n - 1)所属颜色的概率为基准概率加 X%
    b. (m - 1, n)所属颜色的概率为基准概率加 Y%
    c. 如果(m, n - 1)和(m - 1, n)同色，则该颜色的概率为基准概率加 Z%
    d. 其他颜色平分剩下的概率
*/

public class Q1 : MonoBehaviour
{
    private static readonly Color[] COLORS = new Color[]
    {
        Color.red,
        Color.green,
        Color.blue,
        Color.yellow,
        new Color(1f, 0.5f, 0f) // Orange
    };

    // 每个格子的大小
    private const float GRID_ITEM_SIZE = 75f;

    [SerializeField]
    private InputField xInputField = null;

    [SerializeField]
    private InputField yInputField = null;

    [SerializeField]
    private InputField zInputField = null;

    [SerializeField]
    private Transform gridRootNode = null;

    [SerializeField]
    private GameObject gridItemPrefab = null;

    private const int GRID_SIZE = 10;

    public void OnGenerateBtnClick()
    {
        float x = 0f, y = 0f, z = 0f;
        float.TryParse(xInputField.text, out x);
        float.TryParse(yInputField.text, out y);
        float.TryParse(zInputField.text, out z);

        for (int i = gridRootNode.childCount - 1; i >= 0; i--)
        {
            Destroy(gridRootNode.GetChild(i).gameObject);
        }

        int colorCount = COLORS.Length;
        float baseProb = 1f / colorCount;
        int[,] colorMatrix = new int[GRID_SIZE, GRID_SIZE];

        for (int m = 0; m < GRID_SIZE; m++)
        {
            for (int n = 0; n < GRID_SIZE; n++)
            {
                int chosenColor;

                if (m == 0 && n == 0)
                {
                    chosenColor = Random.Range(0, colorCount);
                }
                else
                {
                    int leftColor = n > 0 ? colorMatrix[m, n - 1] : -1;
                    int topColor = m > 0 ? colorMatrix[m - 1, n] : -1;
                    float[] probs = BuildProbabilities(colorCount, baseProb, leftColor, topColor, x, y, z);
                    chosenColor = PickColorByProbability(probs);
                }

                colorMatrix[m, n] = chosenColor;
                CreateGridItem(chosenColor, n, m);
            }
        }
    }

    // 根据邻居颜色和 X/Y/Z 参数构建概率数组
    private float[] BuildProbabilities(int colorCount, float baseProb, int leftColor, int topColor, float x, float y, float z)
    {
        float[] probs = new float[colorCount];

        bool hasLeft = leftColor >= 0;
        bool hasTop = topColor >= 0;

        if (hasLeft && hasTop && leftColor == topColor)
        {
            // 规则 c：左边和上方同色，该颜色概率 = 基准 + Z%
            float boosted = baseProb + z / 100f;
            float other = (1f - boosted) / (colorCount - 1);
            for (int i = 0; i < colorCount; i++)
                probs[i] = (i == leftColor) ? boosted : other;
        }
        else if (hasLeft && hasTop)
        {
            // 规则 a+b：左边和上方不同色
            float leftBoosted = baseProb + x / 100f;
            float topBoosted = baseProb + y / 100f;
            float other = (1f - leftBoosted - topBoosted) / (colorCount - 2);
            for (int i = 0; i < colorCount; i++)
            {
                if (i == leftColor) probs[i] = leftBoosted;
                else if (i == topColor) probs[i] = topBoosted;
                else probs[i] = other;
            }
        }
        else if (hasLeft)
        {
            // 只有左邻居（第一行）
            float boosted = baseProb + x / 100f;
            float other = (1f - boosted) / (colorCount - 1);
            for (int i = 0; i < colorCount; i++)
                probs[i] = (i == leftColor) ? boosted : other;
        }
        else
        {
            // 只有上邻居（第一列）
            float boosted = baseProb + y / 100f;
            float other = (1f - boosted) / (colorCount - 1);
            for (int i = 0; i < colorCount; i++)
                probs[i] = (i == topColor) ? boosted : other;
        }

        return probs;
    }

    // 实例化一个格子
    private void CreateGridItem(int colorIndex, int col, int row)
    {
        GameObject item = Instantiate(gridItemPrefab, gridRootNode);

        Image img = item.GetComponent<Image>();
        if (img != null)
            img.color = COLORS[colorIndex];

        RectTransform rt = item.GetComponent<RectTransform>();
        if (rt != null)
        {
            // 锚点和轴心设为左上角，与 gridRootNode 左上角对齐
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(col * GRID_ITEM_SIZE, -row * GRID_ITEM_SIZE);
            rt.sizeDelta = new Vector2(GRID_ITEM_SIZE, GRID_ITEM_SIZE);
        }
    }

    // 根据概率数组随机选取颜色索引
    private int PickColorByProbability(float[] probs)
    {
        float sum = 0f;
        for (int i = 0; i < probs.Length; i++)
        {
            if (probs[i] < 0f) probs[i] = 0f;
            sum += probs[i];
        }

        if (sum > 0f)
        {
            for (int i = 0; i < probs.Length; i++)
                probs[i] /= sum;
        }
        else
        {
            for (int i = 0; i < probs.Length; i++)
                probs[i] = 1f / probs.Length;
        }

        float rand = Random.value;
        float cumulative = 0f;
        for (int i = 0; i < probs.Length; i++)
        {
            cumulative += probs[i];
            if (rand <= cumulative)
                return i;
        }

        return probs.Length - 1;
    }
}
