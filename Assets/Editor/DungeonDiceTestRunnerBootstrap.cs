using System;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

internal sealed class DungeonDiceTestRunnerBootstrap : ICallbacks
{
    private static readonly string ResultPath = GetArgumentValue("-testResults") ?? "TestResults.xml";
    private static DungeonDiceTestRunnerBootstrap s_instance;
    private readonly TestRunnerApi m_api;

    private DungeonDiceTestRunnerBootstrap()
    {
        m_api = ScriptableObject.CreateInstance<TestRunnerApi>();
        m_api.RegisterCallbacks(this);
    }

    public static void RunTests()
    {
        if (s_instance != null)
        {
            return;
        }

        Debug.Log("DungeonDice Test Runner bootstrap executing.");
        s_instance = new DungeonDiceTestRunnerBootstrap();
        var filter = new Filter
        {
            testMode = UnityEditor.TestTools.TestRunner.Api.TestMode.EditMode,
            assemblyNames = new[] { "DungeonDice.StatusTests" }
        };
        var settings = new ExecutionSettings(filter)
        {
            runSynchronously = true
        };
        s_instance.m_api.Execute(settings);
    }

    public void RunStarted(ITestAdaptor testsToRun)
    {
        Debug.Log($"DungeonDice Test Runner started: {testsToRun.Name}");
    }

    public void TestStarted(ITestAdaptor test)
    {
    }

    public void TestFinished(ITestResultAdaptor result)
    {
    }

    public void RunFinished(ITestResultAdaptor result)
    {
        TestRunnerApi.SaveResultToFile(result, ResultPath);
        Debug.Log($"DungeonDice Test Runner finished: {result.PassCount} passed, {result.FailCount} failed, {result.PassCount + result.FailCount + result.SkipCount} total");
        EditorApplication.Exit(result.FailCount == 0 ? 0 : 1);
    }

    private static string GetArgumentValue(string name)
    {
        var arguments = Environment.GetCommandLineArgs();
        for (var i = 0; i < arguments.Length - 1; i++)
        {
            if (arguments[i] == name)
            {
                return arguments[i + 1];
            }
        }

        return null;
    }
}
