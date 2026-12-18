using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Video;

namespace YasudaHaruto
{
    public sealed partial class RideSceneFlow
    {
        private VideoPlayer m_digest;
        private bool m_listenerWasPaused;

        // タイトルのカメラとワゴンは維持し、動画の間だけ通常の操作と音を止める。
        private bool HandleDigestInput()
        {
            var keys = Keyboard.current;
            bool toggle = keys != null && keys.f8Key.wasPressedThisFrame;
            if (m_digest)
            {
                if (!m_atTitle || toggle || (keys != null && keys.escapeKey.wasPressedThisFrame))
                    StopDigest();
                return true;
            }

            if (!m_atTitle || m_loading || !toggle) return false;
            var entry = FindFirstObjectByType<RideCheckpoints>();
            if (!entry || !entry.DigestClip) return false;

            var host = new GameObject("Title digest");
            host.transform.SetParent(transform, false);
            m_listenerWasPaused = AudioListener.pause;
            AudioListener.pause = true;
            m_digest = host.AddComponent<VideoPlayer>();
            m_digest.playOnAwake = false;
            m_digest.clip = entry.DigestClip;
            m_digest.renderMode = VideoRenderMode.APIOnly;
            m_digest.isLooping = true;
            m_digest.errorReceived += DigestError;
            if (entry.DigestClip.audioTrackCount > 0)
            {
                var audio = host.AddComponent<AudioSource>();
                audio.ignoreListenerPause = !m_listenerWasPaused;
                m_digest.audioOutputMode = VideoAudioOutputMode.AudioSource;
                m_digest.controlledAudioTrackCount = 1;
                m_digest.SetTargetAudioSource(0, audio);
            }
            else m_digest.audioOutputMode = VideoAudioOutputMode.None;
            m_digest.Play();
            return true;
        }

        private void DrawDigest()
        {
            GUI.depth = -10000;
            var screen = new Rect(0, 0, Screen.width, Screen.height);
            GUI.DrawTexture(screen, Texture2D.blackTexture);
            if (m_digest.texture)
                GUI.DrawTexture(screen, m_digest.texture, ScaleMode.ScaleToFit, false);
        }

        private void DigestError(VideoPlayer player, string message)
        {
            Debug.LogWarning(message, player);
            StopDigest();
        }

        private void StopDigest()
        {
            if (!m_digest) return;
            m_digest.errorReceived -= DigestError;
            m_digest.Stop();
            Destroy(m_digest.gameObject);
            m_digest = null;
            AudioListener.pause = m_listenerWasPaused;
        }
    }
}
