using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

public sealed partial class SoloMenu
{
    private const float EntryDuration = .27f;
    private const float TabDuration = .20f;
    private const float FeedbackDuration = .18f;
    private readonly Dictionary<Rect, float> buttonHover = new Dictionary<Rect, float>();
    private readonly Dictionary<Rect, float> togglePosition = new Dictionary<Rect, float>();
    private ConfigEntry<bool> reduceMotion;
    private float entryStarted = -1f;
    private float pageStarted = -1f;
    private float feedbackStarted = -1f;
    private float motionSampleTime = -1f;
    private float motionDelta;
    private float indicatorFrom;
    private float indicatorTab;
    private int motionTab = -1;
    private string motionMessage = "";

    private void StartInterfaceMotion()
    {
        entryStarted = Time.realtimeSinceStartup;
        motionTab = -1;
        motionSampleTime = -1f;
        motionMessage = "";
        buttonHover.Clear();
        togglePosition.Clear();
    }

    private static float MotionProgress(float start, float duration, float now, bool reduced)
    {
        if (reduced || start < 0f)
            return 1f;
        float remaining = 1f - Mathf.Clamp01((now - start) / duration);
        return 1f - remaining * remaining * remaining;
    }

    private void SampleMotion()
    {
        if (Event.current.type != EventType.Repaint)
            return;

        float now = Time.realtimeSinceStartup;
        motionDelta = motionSampleTime < 0f ? 1f / 60f : Mathf.Clamp(now - motionSampleTime, 0f, .05f);
        motionSampleTime = now;
        if (motionTab != tab)
        {
            indicatorFrom = motionTab < 0 ? tab : indicatorTab;
            pageStarted = motionTab < 0 ? -1f : now;
            motionTab = tab;
            buttonHover.Clear();
            togglePosition.Clear();
        }
        float tabProgress = MotionProgress(pageStarted, TabDuration, now, reduceMotion.Value);
        indicatorTab = Mathf.Lerp(indicatorFrom, motionTab, tabProgress);

        if (!string.Equals(motionMessage, message, StringComparison.Ordinal))
        {
            feedbackStarted = now;
            motionMessage = message;
        }
    }

    private float AnimateControl(Dictionary<Rect, float> values, Rect rect, float target, float initial)
    {
        if (reduceMotion.Value)
            return target;
        float current;
        if (!values.TryGetValue(rect, out current))
            current = initial;
        if (Event.current.type == EventType.Repaint)
        {
            current = Mathf.MoveTowards(current, target, motionDelta * 9f);
            values[rect] = current;
        }
        return current;
    }

    private void DrawMotionSetting()
    {
        bool reduced = Toggle(new Rect(20, 473, 160, 30), "Reduce motion", "", reduceMotion.Value);
        if (reduced != reduceMotion.Value)
            reduceMotion.Value = reduced;
    }
}
