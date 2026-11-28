using UnityEngine;

public class DroneAudio : MonoBehaviour {

    #region Singlton Instance DroneAudio
    public static DroneAudio instance;

    private void Awake()
    {
        if (instance != null)
        {
            Debug.LogWarning("More than one instance of Inventory found!");
            return;
        }
        instance = this;
    }

    #endregion

    [Header("Audio Sources")]
    [SerializeField] private AudioSource audioSource1;
    [SerializeField] private AudioSource audioSource2;
    [SerializeField] private AudioSource audioSource3;

    [Header("Audio Clips")]
    [SerializeField] private AudioClip missile;
    [SerializeField] private AudioClip missile2;
    [SerializeField] private AudioClip machinGun;
    [SerializeField] private AudioClip explosion1;
    [SerializeField] private AudioClip explosion2;
    [SerializeField] private AudioClip empty;

    [Header("Ak47 Audio Clips")]
    [SerializeField] private AudioClip akShootSfx;
    [SerializeField] private AudioClip akReloadSfx;
    [SerializeField] private AudioClip akFinalReloadSfx;

    [Header("Drone Audio Clips")]
    [SerializeField] private AudioClip c30ShootSfx;
    [SerializeField] private AudioClip c40ShootSfx;
    [SerializeField] private AudioClip missileShootSfx;
    [SerializeField] private AudioClip hmShootSfx;
    [SerializeField] private AudioClip zoomSfx;

    [Header("Alarm")]
    [SerializeField] private AudioClip miniAlarm1Sfx;
    [SerializeField] private AudioClip miniAlarm2Sfx;
    [SerializeField] private AudioClip alarmSfx;


    #region Disable All Sounds

    public void DisableAllSounds()
    {
        audioSource1.Stop();
        audioSource1.enabled = false;

        audioSource2.Stop();
        audioSource2.enabled = false;

        audioSource3.Stop();
        audioSource3.enabled = false;
    }

    #endregion

    #region Ak47 Weapon Audio

    public void Ak47Shoot()
    {
        if (gameObject == null)
            return;
        audioSource1.PlayOneShot(akShootSfx);
    }

    public void Ak47Reload()
    {
        if (gameObject == null)
            return;
        audioSource1.PlayOneShot(akReloadSfx);
    }

    public void Ak47FinalReload()
    {
        if (gameObject == null)
            return;
        audioSource1.PlayOneShot(akFinalReloadSfx);
    }

    #endregion

    #region Drone 1

    public void Zoom()
    {
        if (gameObject == null)
            return;
        audioSource1.PlayOneShot(zoomSfx);
    }

    public void c30Shoot()
    {
        if (gameObject == null)
            return;
        audioSource1.PlayOneShot(c30ShootSfx);
    }

    public void c40ShootShoot()
    {
        if (gameObject == null)
            return;
        audioSource1.PlayOneShot(c40ShootSfx);
    }

    public void missileShoot()
    {
        if (gameObject == null)
            return;
        audioSource1.PlayOneShot(missileShootSfx);
    }

    public void HmShoot()
    {
        if (gameObject == null)
            return;
        audioSource1.PlayOneShot(hmShootSfx);
    }

    #endregion

    #region Alarm

    public void MiniAlarm_1()
    {
        if (gameObject == null)
            return;
        audioSource1.PlayOneShot(miniAlarm1Sfx);
    }

    public void MiniAlarm_2()
    {
        if (gameObject == null)
            return;
        audioSource1.PlayOneShot(miniAlarm2Sfx);
    }

    public void Alarm()
    {
        if (gameObject == null)
            return;
        audioSource1.PlayOneShot(alarmSfx);
    }

    #endregion

    #region Rocket

    public void MissileSound()
    {
        if (gameObject == null)
            return;
        audioSource1.PlayOneShot(missile);
    }

    public void Missile2Sound()
    {
        if (gameObject == null)
            return;
        audioSource1.PlayOneShot(missile2);
    }

    #endregion

    #region Explosion

    public void Explosion1Sound()
    {
        if (gameObject == null)
            return;
        audioSource2.PlayOneShot(explosion1);
    }

    public void Explosion2Sound()
    {
        if (gameObject == null)
            return;
        audioSource2.PlayOneShot(explosion2);
    }

    #endregion

    #region Empty

    public void EmptyClick()
    {
        if (gameObject == null)
            return;
        audioSource2.PlayOneShot(empty);
    }

    #endregion

}
