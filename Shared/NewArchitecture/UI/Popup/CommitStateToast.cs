using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class CommitStateToast : MonoBehaviour
{
    public RobotEnvironment.EnvironmentCommit commit;
    public TMPro.TMP_Text commitMessage;
    public GameObject inProgressInicator;
    public GameObject failedIndicator;
    public GameObject successIndicator;
    public Button retryButton;
    public bool done;
    public bool success;

    public float dissappearTimer;
    public void Initialize(RobotEnvironment.EnvironmentCommit commit)
    {
        this.commit = commit;
        commitMessage.text = (commit.changes.Count > 0 ? commit.changes.Count + " Changes. " : "") + (commit.delete.Count > 0 ? commit.delete.Count + " deletions. " : "");

        inProgressInicator.gameObject.SetActive(true);
        failedIndicator.gameObject.SetActive(false);
        successIndicator.gameObject.SetActive(false);
        retryButton.gameObject.SetActive(false);

    }

    public void CommitCallback(bool success)
    {
        done = true;
        this.success = success;

        inProgressInicator.gameObject.SetActive(false);
        if (success)
        {
            successIndicator.gameObject.SetActive(true);
            StartCoroutine(Dissapear());

        }
        else
        {
            failedIndicator.gameObject.SetActive(true);
            retryButton.gameObject.SetActive(true);
        }
    }

    public IEnumerator Dissapear()
    {
        yield return new WaitForSeconds(dissappearTimer);
        Destroy(gameObject);
    }


    public void Retry()
    {
        if (done && !success)
        {
            done = false;
            inProgressInicator.gameObject.SetActive(true);
            failedIndicator.gameObject.SetActive(false);
            retryButton.gameObject.SetActive(false);
            StartCoroutine(Cluster.main.Commit(new EnvironmentInfo(EnvironmentManager.main.activeEnvironment), commit, false, delegate (RobotEnvironment.EnvironmentCommit commit, bool success)
            {
                CommitCallback(success);
            }));
        }
    }
}
