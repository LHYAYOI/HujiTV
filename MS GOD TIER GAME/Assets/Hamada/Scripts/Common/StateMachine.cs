//
//ステートマシン
//濱田ルイス
//

using System.Collections.Generic;
using UnityEngine;

public class StateMachine : MonoBehaviour
{
    [SerializeReference] List<StateBase> m_stateList;

    StateBase m_previousState;
    StateBase m_currentState;

    private void Awake()
    {
        if (m_stateList == null)
        {
            return;
        }

        //同じScriptableObjectアセットを複数のボスパーツで共有しても所有者が競合しないように実行時に複製
        for (int i = 0; i < m_stateList.Count; i++)
        {
            if (m_stateList[i] == null)
            {
                continue;
            }

            StateBase state = Instantiate(m_stateList[i]);
            m_stateList[i] = state;
            state.SetStateMachine(this);
            state.SetStateOwner(this.gameObject);
            state.Awake();
        }
    }

    private void Start()
    {
        if (m_stateList == null)
        {
            return;
        }

        foreach (StateBase state in m_stateList)
        {
            if (state == null)
            {
                continue;
            }

            state.Start();
        }
    }

    private void OnDestroy()
    {
        if (m_stateList == null)
        {
            return;
        }

        foreach (StateBase state in m_stateList)
        {
            if (state != null)
            {
                Destroy(state);
            }
        }
    }

    public void Update() 
    {
        if (m_currentState != null)
        {
            m_currentState.UpdateState();
        }
    }

    //ステート切り替え
    public void ChangeState(string stateName)
    {
        if (m_currentState != null)
        {
            m_currentState.ExitState();
        }

        //名前と一致したものと入れ替え
        foreach (StateBase state in m_stateList)
        {
            if (state != null) 
            {
                if (state.GetStateName() == stateName)
                {
                    SwapState(state);

                    break;
                }
            }
        }

        if (m_currentState != null)
        {
            m_currentState.EnterState();
        }
    }

    //ステート切り替え（要素番号で指定）
    public void ChangeState(int stateIndex)
    {
        if (stateIndex >= m_stateList.Count || stateIndex < 0) 
        {
            return;
        }

        if (m_currentState != null)
        {
            m_currentState.ExitState();
        }

        SwapState(m_stateList[stateIndex]);

        if (m_currentState != null)
        {
            m_currentState.EnterState();
        }
    }

    //前のステートに移行
    public void ChangeToPreviousState()
    {
        if (m_currentState != null)
        {
            m_currentState.ExitState();
        }

        SwapState(m_previousState);

        //今（前の）ステートを開始
        if (m_currentState != null)
        {
            m_currentState.EnterState();
        }
    }

    //次の要素番号のステートに移行
    public void ChangeToNextIndexState() 
    {
        int currentIndex = m_stateList.IndexOf(m_currentState);
        int nextIndex = currentIndex + 1;

        if (nextIndex >= m_stateList.Count || m_stateList[currentIndex + 1] == null) 
        {
            return;
        }

        if (m_currentState != null)
        {
            m_currentState.ExitState();
        }

        SwapState(m_stateList[nextIndex]);

        if (m_currentState != null)
        {
            m_currentState.EnterState();
        }
    }

    //前の要素番号のステートに移行
    public void ChangeToPreviousIndexState()
    {
        int currentIndex = m_stateList.IndexOf(m_currentState);
        int previousIndex = currentIndex - 1;

        if (m_stateList[currentIndex - 1] == null)
        {
            return;
        }

        if (m_currentState != null)
        {
            m_currentState.ExitState();
        }

        SwapState(m_stateList[previousIndex]);

        if (m_currentState != null)
        {
            m_currentState.EnterState();
        }
    }

    public StateBase GetCurrentState() { return m_currentState; }

    /// <summary>現在実行中のステートを ExitState() で終了して停止状態にする。</summary>
    public void StopCurrentState()
    {
        if (m_currentState != null)
        {
            m_currentState.ExitState();
            m_previousState = m_currentState;
            m_currentState = null;
        }
    }

    public bool IsCurrentState(string stateName) 
    {
        if (m_currentState == null)
        {
            return false;
        }

        return m_currentState.GetStateName() == stateName;
    }

    //ステートを切り替える
    private void SwapState(StateBase state) 
    {
        if (m_currentState == state) 
        {
            return;
        }

        StateBase tempStateHolder = m_currentState;

        m_currentState = state;

        m_previousState = tempStateHolder;
    }

    //指定したステートを取得

    public T GetState<T>() where T : StateBase
    {
        foreach (StateBase state in m_stateList)
        {
            if (state is T)
            {
                return state as T;
            }
        }
        return null;
    }

    public bool HasStates => m_stateList != null && m_stateList.Count > 0;

    /// <summary>Inspector未設定時のフォールバック用：ランタイムでステート群を登録・初期化する。</summary>
    public void RegisterRuntimeStates(params StateBase[] states)
    {
        if (m_stateList == null)
        {
            m_stateList = new List<StateBase>();
        }
        foreach (StateBase state in states)
        {
            if (state == null) continue;
            m_stateList.Add(state);
            state.SetStateMachine(this);
            state.SetStateOwner(gameObject);
            state.Awake();
            state.Start();
        }
    }
}
