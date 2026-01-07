using System.Collections;
using UnityEngine;
using DG.Tweening;

public class Movement : MonoBehaviour
{
    private Collision coll;
    [HideInInspector]
    public Rigidbody2D rb;
    private AnimationScript anim;

    [Space]
    [Header("Stats")]
    public float speed = 10;
    public float jumpForce = 50;
    public float slideSpeed = 5;
    public float wallJumpLerp = 10;
    public float dashSpeed = 20;

    [Space]
    [Header("Booleans")]
    public bool canMove;
    public bool wallGrab;
    public bool wallJumped;
    public bool wallSlide;
    public bool isDashing;

    [Space]

    private bool groundTouch;
    private bool hasDashed;

    public int side = 1;

    [Space]
    [Header("Polish")]
    public ParticleSystem dashParticle;
    public ParticleSystem jumpParticle;
    public ParticleSystem wallJumpParticle;
    public ParticleSystem slideParticle;

    private float wallStickTimer = 0f;
    public float wallStickDuration = 0.5f; // thời gian đứng yên trước khi trượt

    // Start is called before the first frame update
    void Start()
    {
        coll = GetComponent<Collision>();
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponentInChildren<AnimationScript>();
    }

    public bool jupmStange = false;
    // Update is called once per frame
    void Update()
    {
        float x = Input.GetAxis("Horizontal");
        float y = Input.GetAxis("Vertical");
        float xRaw = Input.GetAxisRaw("Horizontal");
        float yRaw = Input.GetAxisRaw("Vertical");
        Vector2 dir = new Vector2(x, y);

        Walk(dir);
        anim.SetHorizontalMovement(x, y, rb.linearVelocity.y);

        if (coll.onWall && Input.GetKeyDown(KeyCode.V) && canMove)
        {
            if(side != coll.wallSide)
                anim.Flip(side*-1);
            wallGrab = true;
            wallSlide = false;

            if (coll.IsNearLedge())
            {
                Debug.Log("True");
            }
            else
            {
                Debug.Log("False");
            }
        }

        if (!Input.GetKey(KeyCode.V) || !coll.onWall || !canMove)
        {
            wallGrab = false;
            wallSlide = false;
        }

        if (coll.onGround && !isDashing)
        {
            wallJumped = false;
            GetComponent<BetterJumping>().enabled = true;
        }
        
        if (wallGrab && !isDashing)
        {
            rb.gravityScale = 0;
            if(x > .2f || x < -.2f)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0);

            float speedModifier = y > 0 ? .5f : 1;

            rb.linearVelocity = new Vector2(rb.linearVelocity.x, y * (speed * speedModifier));
        }
        else
        {
            rb.gravityScale = 3;
        }

        // --- Trong Update() ---
        if (coll.onWall && !coll.onGround && canWallSlide && wallSlideBlockTimer <= 0f)
        {
            if (x != 0 && !wallGrab)
            {
                if (wallStickTimer < wallStickDuration)
                {
                    rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
                    wallStickTimer += Time.deltaTime;
                    wallSlide = false;
                }
                else
                {
                    wallSlide = true;
                    WallSlide();
                }
            }
        }

        if (wallSlideBlockTimer > 0)
            wallSlideBlockTimer -= Time.deltaTime;



        if (!coll.onWall || coll.onGround)
            wallSlide = false;

        if (Input.GetKeyDown(KeyCode.Space))
        {
            anim.SetTrigger("jump");

            if (coll.onGround)
            {
                Jump(Vector2.up, false);
            }

            else if (coll.onWall && !coll.onGround)
            {
                // 👇 Kiểm tra nếu gần mép tường thì auto jump lên
                if (coll.IsNearLedge())
                {
                    AutoLedgeJump();
                }
                else
                {
                    WallJump();
                }
            }
        }

        if(Input.GetKeyDown(KeyCode.UpArrow) && Input.GetKeyDown(KeyCode.Space) && coll.onWall && !coll.onGround)
        {
            if (coll.IsNearLedge())
            {
                AutoLedgeJump();
            }
        }

        if (Input.GetKeyDown(KeyCode.C) && !hasDashed)
        {
            if(xRaw != 0 || yRaw != 0)
                Dash(xRaw, yRaw);
        }

        if (coll.onGround && !groundTouch)
        {
            GroundTouch();
            groundTouch = true;
        }

        if(!coll.onGround && groundTouch)
        {
            groundTouch = false;
        }

        WallParticle(y);

        if (wallGrab || wallSlide || !canMove)
            return;

        if(x > 0)
        {
            side = 1;
            anim.Flip(side);
        }
        if (x < 0)
        {
            side = -1;
            anim.Flip(side);
        }


    }


    private void AutoLedgeJump()
    {
        StopCoroutine(DisableMovement(0));
        StartCoroutine(DisableMovement(.1f));
        // giữ momentum X, boost Y lên
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce * 0.8f);

        wallJumped = true;

        // chặn wall slide 1 chút để không bị dính lại
        StartCoroutine(WallSlideCooldown());

        // chơi hiệu ứng nhảy
        jumpParticle.Play();
    }


    void GroundTouch()
    {
        hasDashed = false;
        isDashing = false;

        side = anim.sr.flipX ? -1 : 1;

        jumpParticle.Play();
    }

    private void Dash(float x, float y)
    {
        Camera.main.transform.DOComplete();
        Camera.main.transform.DOShakePosition(.2f, .5f, 14, 90, false, true);
        FindFirstObjectByType<RippleEffect>().Emit(Camera.main.WorldToViewportPoint(transform.position));

        hasDashed = true;

        anim.SetTrigger("dash");

        rb.linearVelocity = Vector2.zero;
        Vector2 dir = new Vector2(x, y);

        rb.linearVelocity += dir.normalized * dashSpeed;
        StartCoroutine(DashWait());
    }

    IEnumerator DashWait()
    {
        FindFirstObjectByType<GhostTrail>().ShowGhost();
        StartCoroutine(GroundDash());
        DOVirtual.Float(14, 0, .8f, RigidbodyDrag);

        dashParticle.Play();
        rb.gravityScale = 0;
        GetComponent<BetterJumping>().enabled = false;
        wallJumped = true;
        isDashing = true;

        yield return new WaitForSeconds(.3f);

        dashParticle.Stop();
        rb.gravityScale = 3;
        GetComponent<BetterJumping>().enabled = true;
        wallJumped = false;
        isDashing = false;
    }

    IEnumerator GroundDash()
    {
        yield return new WaitForSeconds(.15f);
        if (coll.onGround)
            hasDashed = false;
    }

    private void WallJump()
    {
        if ((side == 1 && coll.onRightWall) || (side == -1 && !coll.onRightWall))
        {
            side *= -1;
            anim.Flip(side);
        }

        StopCoroutine(DisableMovement(0));
        StartCoroutine(DisableMovement(.1f));

        Vector2 wallDir = coll.onRightWall ? Vector2.left : Vector2.right;

        Vector2 jumpDir = (Vector2.up * 0.9f + wallDir / 1.5f);
        Jump(jumpDir, true);

        wallJumped = true;
        StartCoroutine(WallSlideCooldown()); // 👈 thêm cooldown
    }

    private bool canWallSlide = true;

    IEnumerator WallSlideCooldown()
    {
        canWallSlide = false;
        yield return new WaitForSeconds(0.2f); // thời gian nhỏ để player control
        canWallSlide = true;
    }


    private void WallSlide()
    {
        if(coll.wallSide != side)
         anim.Flip(side * -1);

        if (!canMove)
            return;

        bool pushingWall = false;
        if((rb.linearVelocity.x > 0 && coll.onRightWall) || (rb.linearVelocity.x < 0 && coll.onLeftWall))
        {
            pushingWall = true;
        }
        float push = pushingWall ? 0 : rb.linearVelocity.x;

        rb.linearVelocity = new Vector2(push, -slideSpeed);
    }

    private void Walk(Vector2 dir)
    {
        if (!canMove || wallGrab)
            return;

        float targetSpeed = dir.x * speed;
        float accelRate = coll.onGround ? 20f : 10f;

        // Mượt cả khi wallJumped, không "khóa" X nữa
        float newX = Mathf.Lerp(rb.linearVelocity.x, targetSpeed, accelRate * Time.deltaTime);

        rb.linearVelocity = new Vector2(newX, rb.linearVelocity.y);
    }


    private float wallSlideBlockTimer = 0f; // chặn wallslide khi mới nhảy từ đất

    private void Jump(Vector2 dir, bool wall)
    {
        slideParticle.transform.parent.localScale = new Vector3(ParticleSide(), 1, 1);
        ParticleSystem particle = wall ? wallJumpParticle : jumpParticle;

        rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0);
        rb.linearVelocity += dir * jumpForce;

        particle.Play();

        if (!wall) // nếu nhảy từ ground
        {
            wallSlideBlockTimer = 0.3f; // chặn wallslide trong 0.1s
        }
    }


    IEnumerator DisableMovement(float time)
    {
        canMove = false;
        yield return new WaitForSeconds(time);
        canMove = true;
    }

    void RigidbodyDrag(float x)
    {
        rb.linearDamping = x;
    }

    void WallParticle(float vertical)
    {
        var main = slideParticle.main;

        if (wallSlide || (wallGrab && vertical < 0))
        {
            slideParticle.transform.parent.localScale = new Vector3(ParticleSide(), 1, 1);
            main.startColor = Color.white;
        }
        else
        {
            main.startColor = Color.clear;
        }
    }

    int ParticleSide()
    {
        int particleSide = coll.onRightWall ? 1 : -1;
        return particleSide;
    }
}
