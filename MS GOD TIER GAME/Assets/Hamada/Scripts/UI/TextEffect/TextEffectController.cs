using System;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

public enum TEXT_EFFECT_STATE
{
    Standby,
    Playing,
    Completed
}

[Serializable]
public class TextEffectSetting
{
    public bool m_applyToAllTextFlag = false;

    public bool m_targetSpriteFlag;

    [Tooltip("エフェクトを適用したい文字列")]
    public string m_targetText;

    public string m_targetSpriteName;

    [Tooltip("適用するエフェクト")]
    public TextEffect m_effect;
}

public class TextEffectController : MonoBehaviour
{
    [SerializeField] TMP_Text m_text;
    [SerializeField]　List<TextEffectSetting> m_effectSettings = new();

    Dictionary<TextEffectSetting, bool> m_completedEffects = new();

    float m_elapsedTime;

    TEXT_EFFECT_STATE m_state;

    // 個別再生用のストーリーテキスト速度設定（ScriptableObject自体は書き換えない）
    float m_storyAppearSpeed = 1f;
    bool m_overrideStoryCharTiming = false;
    float m_overrideAppearDurationOfOneChar = 0.3f;
    float m_overrideDelayPerCharacter = 0.15f;

    private void Start()
    {
        m_state = TEXT_EFFECT_STATE.Standby;
    }

    public void SetStoryTextSpeed(float speed)
    {
        m_storyAppearSpeed = Mathf.Max(0.01f, speed);
    }

    public void SetStoryTextTimingOverride(bool enable, float appearDurationOfOneChar, float delayPerCharacter)
    {
        m_overrideStoryCharTiming = enable;
        m_overrideAppearDurationOfOneChar = Mathf.Max(0.001f, appearDurationOfOneChar);
        m_overrideDelayPerCharacter = Mathf.Max(0f, delayPerCharacter);
    }

    public void Play() 
    {
        m_state = TEXT_EFFECT_STATE.Playing;
        m_elapsedTime = 0;

        m_completedEffects.Clear();

        foreach (TextEffectSetting setting in m_effectSettings) 
        {
            if (setting.m_effect == null) 
            {
                continue;
            }

            m_completedEffects.Add(setting, false);
        }
    }

    public void SetText(string text) 
    {
        m_text.text = text;
    }

    public TEXT_EFFECT_STATE GetEffectState()
    {
        return m_state;
    }

    void LateUpdate()
    {
        if (m_state != TEXT_EFFECT_STATE.Playing) 
        {
            return;
        }

        if (m_effectSettings.Count == 0) 
        {
            return;
        }

        m_elapsedTime += Time.deltaTime;

        // 毎回元のメッシュを再生成する
        m_text.ForceMeshUpdate();

        TMP_TextInfo textInfo = m_text.textInfo;

        ModifyMesh(textInfo);

        // 頂点と色の変更を反映
        m_text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32 | TMP_VertexDataUpdateFlags.Uv0);

        //終了処理とか
        CheckEffectCompletion(textInfo);
    }

    private void ModifyMesh(TMP_TextInfo textInfo) 
    {
        foreach (TextEffectSetting setting in m_effectSettings)
        {
            //エフェクトが設定されてるか
            if (setting.m_effect == null)
            {
                continue;
            }

            if (setting.m_applyToAllTextFlag)
            {
                for (int i = 0; i < textInfo.characterCount; i++) 
                {
                    ApplyEffect(setting.m_effect, textInfo, i, i, m_elapsedTime);
                }
            }
            else if (setting.m_targetSpriteFlag)
            {
                ApplyToMatchingSprite(textInfo, setting);
            }
            else 
            {
                //文字の指定があるか
                if (string.IsNullOrEmpty(setting.m_targetText))
                {
                    continue;
                }

                //指定した文字にエフェクトを実行
                ApplyToMatchingText(textInfo, setting);
            }
        }
    }

    private void ApplyToMatchingSprite(
    TMP_TextInfo textInfo,
    TextEffectSetting setting)
    {
        int localIndex = 0;

        for (int i = 0; i < textInfo.characterCount; i++)
        {
            TMP_CharacterInfo charInfo =
                textInfo.characterInfo[i];

            if (charInfo.elementType != TMP_TextElementType.Sprite)
                continue;

            TMP_SpriteCharacter spriteCharacter =
                charInfo.textElement as TMP_SpriteCharacter;

            if (spriteCharacter == null)
                continue;

            if (spriteCharacter.name != setting.m_targetSpriteName)
                continue;

            ApplyEffect(
                setting.m_effect,
                textInfo,
                i,
                localIndex,
                m_elapsedTime
            );

            localIndex++;
        }
    }

    private void ApplyToMatchingText(TMP_TextInfo textInfo, TextEffectSetting setting)
    {
        string target = setting.m_targetText;
         
        int count = textInfo.characterCount;

        // 対象文字列を検索する
        for (int i = 0; i <= count - target.Length; i++)
        {
            bool isMatch = true;

            for (int j = 0; j < target.Length; j++)
            {
                if (textInfo.characterInfo[i + j].character != target[j])
                {
                    isMatch = false;
                    break;
                }
            }

            if (!isMatch) 
            {
                continue;
            }

            // 一致した範囲の全ての文字に適用
            for (int j = 0; j < target.Length; j++)
            {
                ApplyEffect(setting.m_effect, textInfo, i + j, j, m_elapsedTime);
            }

            // 一致範囲の最後まで進める
            i += target.Length - 1;
        }
    }

    private int GetTargetCharacterCount(TMP_TextInfo textInfo, TextEffectSetting setting)
    {
        if (setting.m_applyToAllTextFlag)
            return textInfo.characterCount;

        if (string.IsNullOrEmpty(setting.m_targetText))
            return 0;

        string target = setting.m_targetText;
        int count = textInfo.characterCount;
        int matchCount = 0;

        for (int i = 0; i <= count - target.Length; i++)
        {
            bool isMatch = true;

            for (int j = 0; j < target.Length; j++)
            {
                if (textInfo.characterInfo[i + j].character != target[j])
                {
                    isMatch = false;
                    break;
                }
            }

            if (!isMatch)
                continue;

            matchCount++;
            i += target.Length - 1;
        }

        // 現在のApplyToMatchingTextでは、
        // 一致した範囲ごとにlocalIndexが0から始まる
        return matchCount > 0 ? target.Length : 0;
    }

    private void CheckEffectCompletion(TMP_TextInfo textInfo)
    {
        bool allCompleted = true;

        foreach (TextEffectSetting setting in m_effectSettings)
        {
            if (setting.m_effect == null)
                continue;

            if (!m_completedEffects.TryGetValue(setting, out bool completed))
                continue;

            if (completed)
                continue;

            int characterCount = GetTargetCharacterCount(textInfo, setting);

            float duration = GetEffectDuration(setting.m_effect, characterCount);

            if (m_elapsedTime >= duration)
            {
                m_completedEffects[setting] = true;
            }
            else
            {
                allCompleted = false;
            }
        }

        if (allCompleted)
        {
            m_state = TEXT_EFFECT_STATE.Completed;
        }
    }

    private void ApplyEffect(TextEffect effect, TMP_TextInfo textInfo, int characterIndex, int localIndex, float elapsedTime)
    {
        if (effect is TextStoryTextEffect storyEffect)
        {
            GetStoryTextTiming(storyEffect, out float appearDuration, out float delayPerChar);
            storyEffect.Apply(textInfo, characterIndex, localIndex, elapsedTime, appearDuration, delayPerChar);
            return;
        }

        effect.Apply(textInfo, characterIndex, localIndex, elapsedTime);
    }

    private float GetEffectDuration(TextEffect effect, int characterCount)
    {
        if (effect is TextStoryTextEffect storyEffect)
        {
            GetStoryTextTiming(storyEffect, out float appearDuration, out float delayPerChar);
            return storyEffect.GetDuration(characterCount, appearDuration, delayPerChar);
        }

        return effect.GetDuration(characterCount);
    }

    private void GetStoryTextTiming(TextStoryTextEffect storyEffect, out float appearDuration, out float delayPerChar)
    {
        float baseAppearDuration = m_overrideStoryCharTiming
            ? m_overrideAppearDurationOfOneChar
            : storyEffect.AppearDurationOfOneChar;

        float baseDelayPerChar = m_overrideStoryCharTiming
            ? m_overrideDelayPerCharacter
            : storyEffect.DelayPerCharacter;

        float speed = Mathf.Max(0.01f, m_storyAppearSpeed);
        appearDuration = Mathf.Max(0.001f, baseAppearDuration / speed);
        delayPerChar = baseDelayPerChar / speed;
    }
}
