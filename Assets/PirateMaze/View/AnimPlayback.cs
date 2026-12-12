using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PirateMaze.View
{
    /// <summary>
    /// Играет один клип напрямую, в обход Animator Controller. Нужно потому,
    /// что демо-контроллеры из паков сами перебивают состояние в атаку или смерть.
    /// </summary>
    public sealed class AnimPlayback : MonoBehaviour
    {
        private PlayableGraph _graph;

        public void Play(Animator animator, AnimationClip clip)
        {
            if (animator == null || clip == null) return;

            _graph = PlayableGraph.Create("SingleClip");

            AnimationClipPlayable playable = AnimationClipPlayable.Create(_graph, clip);
            AnimationPlayableOutput output = AnimationPlayableOutput.Create(_graph, "Animation", animator);
            output.SetSourcePlayable(playable);

            _graph.Play();
        }

        private void OnDestroy()
        {
            if (_graph.IsValid()) _graph.Destroy();
        }
    }
}
