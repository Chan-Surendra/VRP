using UnityEngine;
using System;

public class TrialManager : MonoBehaviour
{
    public static TrialManager Instance;

    [Header("References")]
    [SerializeField] private TrialLogger trialLogger;

    [Header("Participant Info")]
    public int participantID = 1;
    public int block = 1;

    private TrialLogEntry currentTrial;
    private float trialStartTimeUnity;

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    // ==============================
    // TRIAL START
    // ==============================
    public void StartTrial(int trialNumber, int condition)
    {
        trialStartTimeUnity = Time.time;

        currentTrial = new TrialLogEntry
        {
            participantID = participantID,
            block = block,
            trialNumber = trialNumber,
            condition = condition,
            trialStartTime = DateTime.Now,

            // default values
            productPurchased = 0,
            shelfLocation = 0,
            shelfOneProductID = 0,
            shelfTwoProductID = 0,
            shelfThreeProductID = 0,
            shelfFourProductID = 0
        };

        Debug.Log($"▶ Trial {trialNumber} STARTED");
    }

    // ==============================
    // DURING TRIAL (called by events)
    // ==============================
    public void RegisterPurchase(int productID, int shelf)
    {
        currentTrial.productPurchased = productID;
        currentTrial.shelfLocation = shelf;
    }

    public void RegisterShelfSetup(int s1, int s2, int s3, int s4)
    {
        currentTrial.shelfOneProductID = s1;
        currentTrial.shelfTwoProductID = s2;
        currentTrial.shelfThreeProductID = s3;
        currentTrial.shelfFourProductID = s4;
    }

    // ==============================
    // TRIAL END
    // ==============================
    public void EndTrial()
    {
        currentTrial.trialEndTime = DateTime.Now;
        currentTrial.trialDuration = Time.time - trialStartTimeUnity;

        trialLogger.LogTrial(currentTrial);

        Debug.Log($"■ Trial {currentTrial.trialNumber} ENDED");
    }
}

