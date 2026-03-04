using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Random = UnityEngine.Random;

/**
**该题目校招岗位可以不作答，社招需要作答。**

按照要求在 {@link Q3.onStartBtnClick} 中编写一段异步任务处理逻辑，具体执行步骤如下：
1. 调用 {@link Q3.loadConfig} 加载配置文件，获取资源列表
2. 根据资源列表调用 {@link Q3.loadFile} 加载资源文件
3. 资源列表中的所有文件加载完毕后，调用 {@link Q3.initSystem} 进行系统初始化
4. 系统初始化完成后，打印日志

附加要求
1. 加载文件时，需要做并发控制，最多并发 3 个文件
2. 加载文件时，需要添加超时控制，超时时间为 3 秒
3. 加载文件失败时，需要对单文件做 backoff retry 处理，重试次数为 3 次
4. 对错误进行捕获并打印输出
*/

public class Q3 : MonoBehaviour
{
    public async void OnStartBtnClick()
    {
        try
        {
            string[] files = await LoadConfig();

            // 最多并发 3 个
            SemaphoreSlim semaphore = new SemaphoreSlim(3, 3);
            List<Task> tasks = new List<Task>();

            foreach (string file in files)
            {
                tasks.Add(LoadFileWithControl(file, semaphore));
            }

            await Task.WhenAll(tasks);

            await InitSystem();

            Debug.Log("加载完成");
        }
        catch (Exception e)
        {
            Debug.LogError($"OnStartBtnClick failed: {e.Message}");
        }
    }

    private async Task LoadFileWithControl(string file, SemaphoreSlim semaphore)
    {
        await semaphore.WaitAsync();
        try
        {
            await LoadFileWithRetry(file, maxRetries: 3, timeoutMs: 3000);
        }
        catch (Exception)
        {
            // 失败不阻断整体流程
        }
        finally
        {
            semaphore.Release();
        }
    }

    /// <summary>
    /// 带超时和指数退避重试的文件加载
    /// </summary>
    private async Task LoadFileWithRetry(string file, int maxRetries, int timeoutMs)
    {
        for (int attempt = 0; attempt < maxRetries; attempt++)
        {
            try
            {
                using (CancellationTokenSource cts = new CancellationTokenSource())
                {
                    Task loadTask = LoadFile(file);
                    Task delayTask = Task.Delay(timeoutMs, cts.Token);

                    Task completedTask = await Task.WhenAny(loadTask, delayTask);

                    if (completedTask == loadTask)
                    {
                        cts.Cancel(); // 取消超时计时
                        await loadTask; // 抛出可能的异常
                        return; // 加载成功，直接返回
                    }
                    else
                    {
                        throw new TimeoutException($"Load file timeout: {file}");
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Load file '{file}' attempt {attempt + 1}/{maxRetries} failed: {e.Message}");

                if (attempt < maxRetries - 1)
                {
                    int backoffMs = (int)Math.Pow(2, attempt) * 1000;
                    Debug.Log($"Retrying '{file}' after {backoffMs}ms...");
                    await Task.Delay(backoffMs);
                }
                else
                {
                    Debug.LogError($"Load file '{file}' failed after {maxRetries} retries: {e.Message}");
                    throw;
                }
            }
        }
    }

    // #region 以下是辅助测试题而写的一些 mock 函数，请勿修改

    /// <summary>
    /// 加载配置文件
    /// </summary>
    /// <returns>文件列表</returns>
    public async Task<string[]> LoadConfig()
    {
        Debug.Log("load config start");
        await Task.Delay(1000);
        if (Random.value > 0.01f)
        {
            Debug.Log("load config success");
            string[] files = new string[100];
            for (int i = 0; i < 100; i++)
            {
                files[i] = $"file-{i}";
            }
            return files;
        }
        else
        {
            Debug.Log("load config failed");
            throw new System.Exception("Load config failed");
        }
    }

    /// <summary>
    /// 加载文件
    /// </summary>
    /// <param name="file">文件名</param>
    /// <returns></returns>
    public async Task LoadFile(string file)
    {
        Debug.Log($"load file start: {file}");
        await Task.Delay(Random.Range(1000, 5000));
        if (Random.value > 0.01f)
        {
            Debug.Log($"load file success: {file}");
        }
        else
        {
            Debug.Log($"load file failed: {file}");
            throw new System.Exception($"Load file failed: {file}");
        }
    }

    /// <summary>
    /// 初始化系统
    /// </summary>
    /// <returns></returns>
    public async Task InitSystem()
    {
        Debug.Log("init system start");
        await Task.Delay(1000);
        Debug.Log("init system success");
    }

    // #endregion
}
