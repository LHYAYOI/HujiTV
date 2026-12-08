//-----------------------------------------------
// RuneTraceController.cs
// 制作日：2026/09/19
// 制作者：安田晴人
// 概要： ルーンのなぞりコントローラー
//-----------------------------------------------

using System;
using System.Collections.Generic;
using UnityEngine;


public enum RUNE_TRACE_STATE
{
    INACTIVE,
    WAITING_STROKE,
    DRAWING,
    WAITING_RELEASE,
    FAILED_WAITING_RELEASE,
    CHARGING,
    WAITING_CAST_RELEASE,
    WAITING_CAST_START
}


public class RuneTraceController
{
    private readonly IRuneTraceView m_view;
    private readonly List<Vector2> m_currentStroke = new();

    private RuneData m_runeData;
    private RuneTraceSession m_session;
    private RuneTraceRealtimeEvaluator m_evaluator;
    private RUNE_TRACE_STATE m_state = RUNE_TRACE_STATE.INACTIVE;
    private int m_strokeIndex;
    private readonly HashSet<int> m_completedStrokes = new();
    // Keep both directions when endpoints coincide; movement decides which path fits.
    private readonly List<(int index, RuneTraceRealtimeEvaluator evaluator)> m_candidates = new();
    private MAGIC_AIM_TYPE m_aimType = MAGIC_AIM_TYPE.THREE_DIRECTIONS;
    private bool m_failureNotified;
    private bool m_inputAvailable = true;

    public bool IsInputAvailable => m_inputAvailable;

    private const float MIN_POINT_DISTANCE = 0.005f;
    // Only the initial touch competes with page turning. Keep tracing tolerance independent.
    private const float MAX_ENDPOINT_TOUCH_RADIUS = 0.04f;
    private const float END_TOLERANCE = 0.025f;
    private const float SAMPLE_INTERVAL = 0.005f;


    public bool IsTracing => m_state != RUNE_TRACE_STATE.INACTIVE;

    public RUNE_TRACE_STATE State => m_state;

    public int CurrentStrokeIndex => m_strokeIndex;

    public float Progress => m_evaluator?.Progress ?? 0f;


    public bool CastsInPlace => m_aimType == MAGIC_AIM_TYPE.IN_PLACE;

    public bool UsesThreeDirections => m_aimType == MAGIC_AIM_TYPE.THREE_DIRECTIONS;


    public bool IsAwaitingCast => m_state == RUNE_TRACE_STATE.WAITING_CAST_RELEASE ||
        m_state == RUNE_TRACE_STATE.WAITING_CAST_START || m_state == RUNE_TRACE_STATE.CHARGING;


    public bool CanBeginStroke => m_inputAvailable && m_state == RUNE_TRACE_STATE.WAITING_STROKE;

    private bool m_castSelectionActive;
    public event Action<bool> CastSelectionChanged;
    public event Action<float> AimPositionChanged;

    public void SetAimPosition(float position)
    {
        if (m_state == RUNE_TRACE_STATE.CHARGING && UsesThreeDirections)
            AimPositionChanged?.Invoke(Mathf.Clamp01(position));
    }

    public event Action<RuneTraceResult> TraceSucceeded;
    public event Action<RuneTraceResult> TraceFailed;
    public event Action<MAGIC_CAST_DIRECTION> CastConfirmed;


    public void SetInputAvailable(bool available)
    {
        if (m_inputAvailable == available)
            return;
        m_inputAvailable = available;
        if (available || m_state == RUNE_TRACE_STATE.INACTIVE)
            return;
        ResetAttempt();
    }


    public RuneTraceController(IRuneTraceView view)
    {
        m_view = view;
    }


    public void BeginTrace(RuneData runeData, MAGIC_AIM_TYPE aimType = MAGIC_AIM_TYPE.THREE_DIRECTIONS)
    {
        Cancel();
        if (runeData == null || runeData.TraceData.Strokes.Count == 0)
            return;

        m_runeData = runeData;
        m_aimType = aimType;
        m_session = new RuneTraceSession();
        ResetAttempt();
    }


    public bool BeginStroke(Vector2 normalizedPosition)
    {
        if (!CanBeginStroke)
            return false;

        var strokes = m_runeData.TraceData.Strokes;
        m_candidates.Clear();
        for (int i = 0; i < strokes.Count; i++)
        {
            var points = strokes[i].Points;
            if (m_completedStrokes.Contains(i) || points.Count < 2)
                continue;

            AddCandidate(i, points, normalizedPosition, false);
            AddCandidate(i, points, normalizedPosition, true);
        }
        if (m_candidates.Count == 0)
            return false;

        (m_strokeIndex, m_evaluator) = m_candidates[0];
        m_currentStroke.Clear();
        m_state = RUNE_TRACE_STATE.DRAWING;
        m_currentStroke.Add(normalizedPosition);
        UpdateDeviation();
        m_view.UpdateCurrentStroke(m_currentStroke);
        return true;
    }

    private void AddCandidate(int index, IReadOnlyList<Vector2> points, Vector2 start, bool reverse)
    {
        var rule = m_runeData.Rule;
        Vector2 endpoint = points[reverse ? points.Count - 1 : 0];
        if (Vector2.Distance(start, endpoint) > Mathf.Min(rule.StartTolerance, MAX_ENDPOINT_TOUCH_RADIUS))
            return;

        if (reverse)
        {
            var reversed = new List<Vector2>(points);
            reversed.Reverse();
            points = reversed;
        }
        var evaluator = new RuneTraceRealtimeEvaluator(points, rule.DistanceTolerance,
            rule.StartTolerance, rule.EndTolerance, SAMPLE_INTERVAL);
        if (evaluator.Begin(start))
            m_candidates.Add((index, evaluator));
    }


    public void AddPoint(Vector2 normalizedPosition)
    {
        if (!m_inputAvailable || m_state != RUNE_TRACE_STATE.DRAWING)
            return;

        Vector2 previous = m_currentStroke[m_currentStroke.Count - 1];
        if (Vector2.Distance(previous, normalizedPosition) < MIN_POINT_DISTANCE)
            return;

        var result = RUNE_REALTIME_RESULT.FAILED;
        for (int i = m_candidates.Count - 1; i >= 0; i--)
        {
            var candidate = m_candidates[i];
            var evaluation = candidate.evaluator.EvaluateSegment(previous, normalizedPosition);
            if (evaluation == RUNE_REALTIME_RESULT.FAILED)
            {
                m_candidates.RemoveAt(i);
                continue;
            }
            if (result == RUNE_REALTIME_RESULT.FAILED ||
                candidate.evaluator.NormalizedDeviation < m_evaluator.NormalizedDeviation ||
                evaluation == RUNE_REALTIME_RESULT.COMPLETED)
            {
                (m_strokeIndex, m_evaluator) = candidate;
                result = evaluation;
            }
            if (result == RUNE_REALTIME_RESULT.COMPLETED)
                break;
        }

        m_currentStroke.Add(normalizedPosition);
        UpdateDeviation();
        m_view.UpdateCurrentStroke(m_currentStroke);

        if (result == RUNE_REALTIME_RESULT.FAILED)
        {
            m_state = RUNE_TRACE_STATE.FAILED_WAITING_RELEASE;
            NotifyFailure();
            Debug.Log($"Rune : Failed / Stroke={m_strokeIndex + 1}, Progress={Progress:P1}");
            return;
        }

        if (result != RUNE_REALTIME_RESULT.COMPLETED)
            return;

        CompleteCurrentStroke();
    }


    // Only a real release inside the rune area gets the extra endpoint tolerance.
    public void EndStroke(Vector2 releasePosition)
    {
        AddPoint(releasePosition);
        if (m_state == RUNE_TRACE_STATE.DRAWING)
        {
            float closestEnd = float.PositiveInfinity;
            foreach (var candidate in m_candidates)
            {
                if ((m_currentStroke.Count > 1 || candidate.evaluator.IsTap) &&
                    candidate.evaluator.IsNearEndOnRelease(releasePosition, out float distance) && distance < closestEnd)
                {
                    (m_strokeIndex, m_evaluator) = candidate;
                    closestEnd = distance;
                }
            }
            if (closestEnd < float.PositiveInfinity)
                CompleteCurrentStroke();
        }
        EndStroke();
    }


    public void EndStroke()
    {
        switch (m_state)
        {
            case RUNE_TRACE_STATE.WAITING_RELEASE:
                m_evaluator = null;
                m_currentStroke.Clear();
                m_state = RUNE_TRACE_STATE.WAITING_STROKE;
                Debug.Log($"Rune : Completed Strokes={m_completedStrokes.Count}");
                break;

            case RUNE_TRACE_STATE.DRAWING:
            case RUNE_TRACE_STATE.FAILED_WAITING_RELEASE:
                Debug.Log("Rune : Attempt Failed");
                NotifyFailure();
                ResetAttempt();
                break;

            case RUNE_TRACE_STATE.WAITING_CAST_RELEASE:
                m_state = RUNE_TRACE_STATE.WAITING_CAST_START;
                break;

            case RUNE_TRACE_STATE.CHARGING:
                Debug.Log("Rune : Invalid Cast");
                NotifyFailure();
                ResetAttempt();
                break;

        }
    }


    // 現在のストロークを完了する
    private void CompleteCurrentStroke()
    {
        // ストロークをセッションに追加する
        m_session.AddStroke(m_currentStroke);
        BookHaptics.Play(BOOK_HAPTIC.STROKE);

        // ビューにストローク完了を通知する
        m_view.EndStroke();

        m_completedStrokes.Add(m_strokeIndex);
        if (m_completedStrokes.Count == m_runeData.TraceData.Strokes.Count)
        {
            if (m_view is IRuneTraceFeedbackView feedback)
                feedback.PlayCompletion();
            // すべてのストロークが完了した場合、詠唱を確定する
            m_state = RUNE_TRACE_STATE.WAITING_CAST_RELEASE;
            if (!CastsInPlace) SetCastSelectionActive(true);
            Debug.Log("Rune : Release before aiming");
        }
        else
        {// 次のストロークを待機する
            m_state = RUNE_TRACE_STATE.WAITING_RELEASE;
        }
    }


    // ルーンの詠唱を確定する
    public bool TryBeginCast()
    {
        if (!m_inputAvailable || m_state != RUNE_TRACE_STATE.WAITING_CAST_START ||
            (m_view is IRuneCastPresentation presentation && !presentation.IsCastReady))
            return false;
        m_state = RUNE_TRACE_STATE.CHARGING;
        return true;
    }


    public void CancelCastGesture()
    {
        if (m_state == RUNE_TRACE_STATE.CHARGING)
            m_state = RUNE_TRACE_STATE.WAITING_CAST_START;
    }


    public void ConfirmCast(MAGIC_CAST_DIRECTION direction)
    {
        if (!m_inputAvailable || m_state != RUNE_TRACE_STATE.CHARGING)
        {
            return;
        }

        if (!UsesThreeDirections && direction != MAGIC_CAST_DIRECTION.CENTER)
            return;

        Debug.Log($"Rune : Cast Confirmed / Direction={direction}");
        if (m_view is IRuneCastPresentation presentation)
            presentation.LaunchCast(direction);
        m_castSelectionActive = false; // CAST_MAGIC closes the selection on the PC.
        ResetAttempt();
        BookHaptics.Play(BOOK_HAPTIC.LAUNCH);
        CastConfirmed?.Invoke(UsesThreeDirections ? direction : MAGIC_CAST_DIRECTION.NONE);
    }


    public void Cancel()
    {
        SetCastSelectionActive(false);
        m_state = RUNE_TRACE_STATE.INACTIVE;
        m_completedStrokes.Clear();
        m_candidates.Clear();
        m_strokeIndex = 0;
        m_evaluator = null;
        m_runeData = null;
        m_currentStroke.Clear();
        m_session?.Clear();
        m_session = null;
        m_view.Clear();
    }


    private void UpdateDeviation()
    {
        if (m_view is IRuneTraceFeedbackView feedback)
            feedback.SetTraceDeviation(m_evaluator?.NormalizedDeviation ?? 0f);
    }


    private void SetCastSelectionActive(bool active)
    {
        if (m_castSelectionActive == active)
            return;
        m_castSelectionActive = active;
        CastSelectionChanged?.Invoke(active);
    }


    private void NotifyFailure()
    {
        if (m_failureNotified)
            return;
        m_failureNotified = true;
        BookHaptics.Play(BOOK_HAPTIC.MISTAKE);
        var result = new RuneTraceResult(0f, 0f, m_session.StrokeCount, false);
        m_view.PlayFailure(result);
        TraceFailed?.Invoke(result);
    }


    private void ResetAttempt()
    {
        SetCastSelectionActive(false);
        m_failureNotified = false;
        m_session ??= new RuneTraceSession();
        m_session.Clear();
        m_currentStroke.Clear();
        m_completedStrokes.Clear();
        m_candidates.Clear();
        m_strokeIndex = 0;
        m_evaluator = null;
        m_state = RUNE_TRACE_STATE.WAITING_STROKE;
        m_view.BeginTrace(m_runeData);
    }
}
