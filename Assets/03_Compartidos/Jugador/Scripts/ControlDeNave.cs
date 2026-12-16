using UnityEngine;

/// <summary>
/// Vuelo 2.5D con física simplificada (avanza en +X, el cabeceo gira en Z).
/// Hay que usar las dos manos:
///   mano izquierda  -> D / A: subir / bajar la potencia (la palanca se queda donde la dejes),
///                      Shift: frenos (ruedas en tierra, aerofrenos en el aire);
///   mano derecha    -> flechas arriba / abajo: morro arriba / abajo.
/// La potencia empuja hacia donde apunta el morro. La sustentación depende de la
/// velocidad y del ángulo de ataque: en tierra hay que rodar hasta la velocidad de
/// rotación y recién ahí levantar el morro. Con demasiado ángulo o muy poca velocidad
/// el avión entra en pérdida y cae. Sin combustible el motor se apaga y solo planea.
///   Acrobacias (cuestan combustible, dan puntos y se encadenan en combos):
///   Q = tonel (giro de 360° y esquiva: invulnerable mientras gira), E = looping.
/// </summary>
public class ControlDeNave : MonoBehaviour
{
    [Header("Teclas - mano izquierda (motor y frenos)")]
    public KeyCode teclaMasPotencia = KeyCode.D;
    public KeyCode teclaMenosPotencia = KeyCode.A;
    public KeyCode teclaFrenos = KeyCode.LeftShift;

    [Header("Teclas - mano derecha (cabeceo)")]
    public KeyCode teclaMorroArriba = KeyCode.UpArrow;
    public KeyCode teclaMorroAbajo = KeyCode.DownArrow;

    [Header("Gravedad invertida")]
    [Tooltip("Invierte la gravedad (el avión vuela boca abajo y cae hacia arriba). Los niveles también pueden hacerlo con InvertirGravedad() o con una ZonaDeGravedad.")]
    public KeyCode teclaInvertirGravedad = KeyCode.G;
    [Tooltip("Segundos mínimos entre dos inversiones hechas con la tecla.")]
    public float enfriamientoInversion = 1f;
    [Tooltip("Velocidad (grados/s) del giro visual al invertir la gravedad.")]
    public float velocidadVuelco = 360f;
    [Tooltip("Arranca el nivel con la gravedad invertida.")]
    public bool gravedadInvertidaAlInicio = false;
    [Tooltip("Con la gravedad invertida las flechas se invierten (arriba baja el morro).")]
    public bool invertirCabeceoConGravedad = true;
    [Tooltip("Con la gravedad invertida D y A se invierten (D baja la potencia, A la sube).")]
    public bool invertirPotenciaConGravedad = true;

    [Header("Acrobacias - mano izquierda")]
    public KeyCode teclaTonel = KeyCode.Q;
    public KeyCode teclaLooping = KeyCode.E;
    [Tooltip("Velocidad mínima para intentar una acrobacia. Se puede intentar también en pérdida (tirando del morro): la acrobacia es justo la forma de salir.")]
    public float velocidadMinimaAcrobacia = 12f;
    [Tooltip("El looping se hace al menos a esta velocidad, aunque se empiece más lento.")]
    public float velocidadMinimaLooping = 16f;
    [Tooltip("Combustible que cuesta cada acrobacia.")]
    public float costoTonel = 0.5f;
    public float costoLooping = 1f;
    public float duracionTonel = 0.75f;
    public float duracionLooping = 2.2f;
    [Tooltip("El looping avanza hacia delante esta fracción de la velocidad (0 = círculo perfecto).")]
    public float avanceLooping = 0.4f;
    [Tooltip("Segundos de espera entre una acrobacia y la siguiente.")]
    public float enfriamientoAcrobacia = 0.3f;

    [Header("Motor")]
    [Tooltip("Aceleración (m/s²) a plena potencia, en la dirección del morro.")]
    public float empujeMaximo = 7f;
    [Tooltip("Fracción de potencia que sube por segundo al mantener la tecla.")]
    public float subidaPotencia = 0.5f;
    public float bajadaPotencia = 0.8f;

    [Header("Aerodinámica")]
    [Tooltip("Sustentación (m/s²) = coef * velocidad² * Cl. Con 0.0614 y Cl 0.47 se sostiene a ~22 m/s.")]
    public float coeficienteSustentacion = 0.0614f;
    [Tooltip("Grados de ángulo de ataque 'gratis' del ala curva.")]
    public float anguloCeroSustentacion = 2f;
    [Tooltip("Ángulo de ataque a partir del cual el ala entra en pérdida.")]
    public float anguloDePerdida = 15f;
    public float arrastreParasito = 0.009f;
    public float arrastreInducido = 0.012f;
    [Tooltip("Por debajo de esta velocidad los mandos pierden eficacia.")]
    public float velocidadControl = 12f;
    [Tooltip("En tierra: velocidad mínima para poder levantar el morro.")]
    public float velocidadRotacion = 15f;

    [Header("Cabeceo")]
    public float velocidadCabeceo = 55f;
    [Tooltip("Qué tan rápido el morro tiende a alinearse con la trayectoria si sueltas los mandos.")]
    public float estabilidadCabeceo = 0.6f;
    [Tooltip("Ángulo de ataque al que se estabiliza con los mandos sueltos.")]
    public float anguloDeAtaqueCrucero = 5f;
    [Tooltip("Inclinación máxima con el morro arriba (grados). Un avión real no se empina más que esto.")]
    public float cabeceoMaximo = 35f;
    [Tooltip("Inclinación máxima en picada (grados, negativo).")]
    public float cabeceoMinimo = -30f;
    public float cabeceoMaximoEnTierra = 14f;
    [Tooltip("En pérdida el morro cae solo a esta velocidad (grados/s), aunque sigas tirando hacia arriba.")]
    public float caidaMorroEnPerdida = 25f;

    [Header("Tierra y frenos")]
    public float friccionRodadura = 1.5f;
    public float frenadoRuedas = 12f;
    public float aerofrenos = 5f;
    [Tooltip("Velocidad contra la superficie (m/s) desde la que un toque cuenta como colisión peligrosa. 0 = desactivado.")]
    public float velocidadAterrizajeBrusco = 9f;
    public float limiteDeSeguridad = 45f;

    /// <summary>Lo apaga NaveJugador.Detener() al terminar el nivel.</summary>
    public bool ControlHabilitado { get; set; } = true;
    public bool MotorActivo { get; private set; }

    /// <summary>Palanca de potencia, de 0 a 1.</summary>
    public float Potencia { get; private set; }
    /// <summary>Cabeceo en grados (positivo = morro arriba).</summary>
    public float Cabeceo => cabeceo;
    /// <summary>Hacia dónde apunta el morro (los disparos salen por aquí).</summary>
    public Vector3 Morro
    {
        get
        {
            float rad = cabeceo * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(rad), Mathf.Sin(rad) * Signo, 0f);
        }
    }

    /// <summary>
    /// Con la gravedad invertida el avión cae hacia arriba y vuela boca abajo. Toda la
    /// física se calcula en un mundo "espejo" (como si la gravedad fuera normal) y solo
    /// se pasa al mundo real al aplicar fuerzas, así que el vuelo se comporta igual.
    /// </summary>
    public bool GravedadInvertida { get; private set; }
    float Signo => GravedadInvertida ? -1f : 1f;
    Vector3 MorroEspejo
    {
        get
        {
            float rad = cabeceo * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f);
        }
    }

    /// <summary>Alterna la gravedad. El cabeceo en pantalla no cambia al invertir.</summary>
    public void InvertirGravedad()
    {
        EstablecerGravedadInvertida(!GravedadInvertida);
    }

    public void EstablecerGravedadInvertida(bool invertida)
    {
        if (invertida == GravedadInvertida)
            return;

        GravedadInvertida = invertida;
        // En el mundo espejo el ángulo del morro cambia de signo; en pantalla se mantiene.
        cabeceo = -cabeceo;
        ultimaInversion = Time.time;
        EventosDeJuego.RaiseGravedadInvertida(invertida);
    }
    /// <summary>Acrobacia en curso (null si no hay ninguna).</summary>
    public TipoAcrobacia? AcrobaciaActual { get; private set; }
    /// <summary>Avance de la acrobacia en curso, de 0 a 1.</summary>
    public float ProgresoAcrobacia { get; private set; }
    /// <summary>true mientras los mandos están invertidos por la gravedad.</summary>
    public bool MandosInvertidos => GravedadInvertida && (invertirCabeceoConGravedad || invertirPotenciaConGravedad);
    public float VelocidadAire { get; private set; }
    public bool EnTierra { get; private set; }
    public bool EnPerdida { get; private set; }

    private Rigidbody rigidBody;
    private AudioSource audioSource;
    private CombustibleNave combustible;
    private ColisionesNave colisiones;

    private float cabeceo;
    private float entradaPotencia;
    private float entradaCabeceo;
    private bool entradaFrenos;
    private bool entradaExterna;
    private bool contactoSuelo;
    private float ultimaInversion = -100f;
    private float vuelcoActual;
    private float giroTonel;
    private float tiempoAcrobacia;
    private float finAcrobacia = -100f;
    private float ultimoRechazo = -100f;
    private float cabeceoInicioLooping, anguloVueloLooping, anguloInicialLooping, velocidadLooping;

    /// <summary>
    /// Sustituye al teclado (pruebas automáticas, tutoriales, repeticiones).
    /// Potencia y cabeceo van de -1 a 1.
    /// </summary>
    public void UsarEntradaExterna(float cambioPotencia, float cabeceoPedido, bool frenos)
    {
        entradaExterna = true;
        entradaPotencia = Mathf.Clamp(cambioPotencia, -1f, 1f);
        entradaCabeceo = Mathf.Clamp(cabeceoPedido, -1f, 1f);
        entradaFrenos = frenos;
    }

    void Start()
    {
        rigidBody = GetComponent<Rigidbody>();
        audioSource = GetComponent<AudioSource>();
        if (audioSource != null) AjustesSonido.Registrar(audioSource, false);
        combustible = GetComponent<CombustibleNave>();
        colisiones = GetComponent<ColisionesNave>();

        if (rigidBody == null)
        {
            Debug.LogError("El avion necesita un Rigidbody.");
            enabled = false;
            return;
        }

        rigidBody.useGravity = false; // la gravedad la aplicamos nosotros para poder invertirla
        rigidBody.linearDamping = 0f;
        rigidBody.angularDamping = 0f;
        rigidBody.interpolation = RigidbodyInterpolation.Interpolate;
        rigidBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        // El cabeceo lo fija este script; la física no debe girar el avión.
        rigidBody.constraints = RigidbodyConstraints.FreezePositionZ |
                                RigidbodyConstraints.FreezeRotationX |
                                RigidbodyConstraints.FreezeRotationY |
                                RigidbodyConstraints.FreezeRotationZ;

        QuitarFriccionDeColliders();

        GravedadInvertida = gravedadInvertidaAlInicio;
        vuelcoActual = GravedadInvertida ? 180f : 0f;
        cabeceo = 0f;
        rigidBody.rotation = Quaternion.identity;
    }

    // La fricción la simulamos nosotros (rodadura y frenos); la del collider frenaría el despegue.
    void QuitarFriccionDeColliders()
    {
        PhysicsMaterial liso = new PhysicsMaterial("NaveSinFriccion")
        {
            dynamicFriction = 0f,
            staticFriction = 0f,
            bounciness = 0f,
            frictionCombine = PhysicsMaterialCombine.Minimum,
            bounceCombine = PhysicsMaterialCombine.Minimum
        };

        foreach (Collider c in GetComponentsInChildren<Collider>())
            if (!c.isTrigger)
                c.sharedMaterial = liso;
    }

    void Update()
    {
        if (!entradaExterna)
        {
            entradaPotencia = AxisTeclas(teclaMasPotencia, teclaMenosPotencia);
            entradaCabeceo = AxisTeclas(teclaMorroArriba, teclaMorroAbajo);
            if (GravedadInvertida)
            {
                if (invertirPotenciaConGravedad) entradaPotencia = -entradaPotencia;
                if (invertirCabeceoConGravedad) entradaCabeceo = -entradaCabeceo;
            }
            entradaFrenos = Input.GetKey(teclaFrenos) || Input.GetKey(KeyCode.RightShift);

            if (ControlHabilitado && Input.GetKeyDown(teclaInvertirGravedad) && Time.time - ultimaInversion >= enfriamientoInversion && !AcrobaciaActual.HasValue)
                InvertirGravedad();

            if (Input.GetKeyDown(teclaTonel))
                IntentarAcrobacia(TipoAcrobacia.Tonel);
            if (Input.GetKeyDown(teclaLooping))
                IntentarAcrobacia(TipoAcrobacia.Looping);
        }

        if (audioSource == null)
            return;

        if (MotorActivo)
        {
            audioSource.pitch = Mathf.Lerp(0.8f, 1.4f, Potencia);
            if (!audioSource.isPlaying)
                audioSource.Play();
        }
        else if (audioSource.isPlaying)
        {
            audioSource.Stop();
        }
    }

    static float AxisTeclas(KeyCode positiva, KeyCode negativa)
    {
        return (Input.GetKey(positiva) ? 1f : 0f) - (Input.GetKey(negativa) ? 1f : 0f);
    }

    void FixedUpdate()
    {
        if (rigidBody == null)
            return;

        float dt = Time.fixedDeltaTime;
        EnTierra = contactoSuelo;
        contactoSuelo = false;

        bool mandos = ControlHabilitado;
        float pedidoPotencia = mandos ? entradaPotencia : 0f;
        float signo = Signo;
        // Las flechas son relativas a la pantalla: arriba siempre sube el morro en pantalla.
        float pedidoCabeceo = mandos ? entradaCabeceo * signo : 0f;
        bool frenos = mandos && entradaFrenos;

        ActualizarPotencia(pedidoPotencia, dt);

        Vector3 v = rigidBody.linearVelocity;
        v.z = 0f;
        v.y *= signo; // mundo espejo: aquí "arriba" es siempre contra la gravedad
        float velocidad = v.magnitude;
        VelocidadAire = velocidad;

        if (ActualizarAcrobacia(dt))
        {
            AplicarRotacion(dt, signo); // el looping lleva el movimiento: sin aerodinámica
            return;
        }

        float trayectoria = velocidad > 0.5f ? Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg : cabeceo;
        float ataque = Mathf.DeltaAngle(trayectoria, cabeceo) + anguloCeroSustentacion;
        float cl = CoeficienteDeSustentacion(ataque);
        EnPerdida = !EnTierra && velocidad > 3f && Mathf.Abs(ataque) > anguloDePerdida;

        Vector3 morro = MorroEspejo;
        Vector3 aceleracion = morro * (empujeMaximo * Potencia);

        if (velocidad > 0.5f)
        {
            Vector3 dirV = v / velocidad;
            float v2 = velocidad * velocidad;

            // Sustentación: perpendicular a la trayectoria, solo si el aire entra por el morro.
            if (Vector3.Dot(v, morro) > 0f)
            {
                Vector3 dirSustentacion = new Vector3(-dirV.y, dirV.x, 0f);
                aceleracion += dirSustentacion * (coeficienteSustentacion * v2 * cl);
            }

            float arrastre = (arrastreParasito + arrastreInducido * cl * cl) * v2;
            if (frenos && !EnTierra)
                arrastre += aerofrenos;
            aceleracion -= dirV * arrastre;
        }

        aceleracion.y *= signo;
        aceleracion += Physics.gravity * signo;
        rigidBody.AddForce(aceleracion, ForceMode.Acceleration);

        ActualizarCabeceo(pedidoCabeceo, velocidad, trayectoria, dt);

        if (EnTierra)
        {
            float rodadura = friccionRodadura + (frenos ? frenadoRuedas : 0f);
            Vector3 vel = rigidBody.linearVelocity;
            vel.x = Mathf.MoveTowards(vel.x, 0f, rodadura * dt);
            rigidBody.linearVelocity = vel;
        }

        AplicarRotacion(dt, signo);
    }

    void AplicarRotacion(float dt, float signo)
    {
        if (rigidBody.linearVelocity.magnitude > limiteDeSeguridad)
            rigidBody.linearVelocity = rigidBody.linearVelocity.normalized * limiteDeSeguridad;

        rigidBody.angularVelocity = Vector3.zero;
        vuelcoActual = Mathf.MoveTowards(vuelcoActual, GravedadInvertida ? 180f : 0f, velocidadVuelco * dt);
        // Cabeceo real (en pantalla) y, al invertir, giro de 180° sobre el eje del morro (más el tonel).
        rigidBody.MoveRotation(Quaternion.Euler(0f, 0f, cabeceo * signo) * Quaternion.Euler(vuelcoActual + giroTonel, 0f, 0f));
    }

    // ------------------------------------------------------------------ acrobacias
    /// <summary>Inicia una acrobacia si hay velocidad, combustible y la nave está en el aire.</summary>
    public bool IntentarAcrobacia(TipoAcrobacia tipo)
    {
        if (!ControlHabilitado || AcrobaciaActual.HasValue || Time.time < finAcrobacia + enfriamientoAcrobacia)
            return false;

        if (EnTierra)
            return Rechazar("DESPEGA PRIMERO");
        if (VelocidadAire < velocidadMinimaAcrobacia)
            return Rechazar("MUY LENTO PARA ACROBACIAS");

        if (tipo == TipoAcrobacia.Looping && !HayEspacioParaLooping())
            return Rechazar("SIN ESPACIO ARRIBA PARA EL LOOPING");

        float costo = tipo == TipoAcrobacia.Looping ? costoLooping : costoTonel;
        if (combustible != null && !combustible.Gastar(costo))
            return Rechazar("SIN COMBUSTIBLE PARA ACROBACIAS");

        AcrobaciaActual = tipo;
        EnPerdida = false; // la acrobacia retoma el control del avión
        tiempoAcrobacia = 0f;
        ProgresoAcrobacia = 0f;

        if (tipo == TipoAcrobacia.Tonel)
        {
            // Esquiva: durante el giro no cuentan los impactos peligrosos.
            if (colisiones != null)
                colisiones.DarInvulnerabilidad(duracionTonel + 0.1f);
        }
        else
        {
            Vector3 v = rigidBody.linearVelocity;
            v.y *= Signo;
            velocidadLooping = Mathf.Max(v.magnitude, velocidadMinimaLooping);
            anguloInicialLooping = anguloVueloLooping = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
            cabeceoInicioLooping = cabeceo;
        }
        return true;
    }

    // El looping sube unos 2 radios por encima del punto de partida: con un techo, una copa o una
    // torre encima chocaría y se cancelaría. Se avisa antes (sin gastar combustible).
    bool HayEspacioParaLooping()
    {
        float velocidad = Mathf.Max(VelocidadAire, velocidadMinimaLooping);
        float radio = velocidad * duracionLooping / (2f * Mathf.PI);
        float alto = radio * 2f + 2f;
        Vector3 arriba = new Vector3(0f, Signo, 0f);
        foreach (RaycastHit golpe in Physics.RaycastAll(rigidBody.position, arriba, alto, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (!golpe.collider.transform.IsChildOf(transform))
                return false;
        return true;
    }

    bool Rechazar(string motivo)
    {
        if (Time.time - ultimoRechazo > 1.2f)
        {
            ultimoRechazo = Time.time;
            EventosDeJuego.RaiseAcrobaciaRechazada(motivo);
        }
        return false;
    }

    /// <returns>true si el looping controla el movimiento este paso.</returns>
    bool ActualizarAcrobacia(float dt)
    {
        if (!AcrobaciaActual.HasValue)
            return false;

        TipoAcrobacia tipo = AcrobaciaActual.Value;
        float duracion = tipo == TipoAcrobacia.Looping ? duracionLooping : duracionTonel;
        tiempoAcrobacia += dt;
        float t = Mathf.Clamp01(tiempoAcrobacia / duracion);
        ProgresoAcrobacia = t;

        if (tipo == TipoAcrobacia.Tonel)
        {
            giroTonel = Mathf.SmoothStep(0f, 360f, t);
            if (t >= 1f)
                TerminarAcrobacia(true);
            return false;
        }

        // Looping: el morro y la trayectoria giran juntos, a velocidad constante.
        float paso = 360f / duracion * dt;
        if (t >= 1f)
        {
            cabeceo = cabeceoInicioLooping;
            anguloVueloLooping = anguloInicialLooping;
        }
        else
        {
            cabeceo += paso;
            anguloVueloLooping += paso;
        }
        float rad = anguloVueloLooping * Mathf.Deg2Rad;
        float avance = avanceLooping * velocidadLooping * Mathf.Sin(t * Mathf.PI); // nula al entrar y al salir
        rigidBody.linearVelocity = new Vector3(Mathf.Cos(rad) * velocidadLooping + avance, Mathf.Sin(rad) * velocidadLooping * Signo, 0f);
        if (t >= 1f)
            TerminarAcrobacia(true);
        return true;
    }

    void TerminarAcrobacia(bool completada)
    {
        TipoAcrobacia? tipo = AcrobaciaActual;
        AcrobaciaActual = null;
        ProgresoAcrobacia = 0f;
        giroTonel = 0f;
        finAcrobacia = Time.time;
        if (completada && tipo.HasValue)
            EventosDeJuego.RaiseAcrobacia(tipo.Value);
    }

    // Un choque corta el looping: el morro vuelve a un ángulo normal y no se cobra la acrobacia.
    void CancelarLooping()
    {
        if (AcrobaciaActual != TipoAcrobacia.Looping)
            return;

        cabeceo = Mathf.Clamp(Mathf.DeltaAngle(0f, cabeceo), cabeceoMinimo, cabeceoMaximo);
        TerminarAcrobacia(false);
    }

    void ActualizarPotencia(float pedido, float dt)
    {
        bool hayCombustible = combustible == null || combustible.TieneCombustible;

        if (!hayCombustible)
            Potencia = 0f;
        else if (!ControlHabilitado)
            Potencia = Mathf.MoveTowards(Potencia, 0f, bajadaPotencia * dt);
        else
            Potencia = Mathf.Clamp01(Potencia + pedido * (pedido > 0f ? subidaPotencia : bajadaPotencia) * dt);

        bool motor = hayCombustible && Potencia > 0.05f;
        if (motor != MotorActivo)
        {
            MotorActivo = motor;
            EventosDeJuego.RaiseMotor(motor);
        }

        if (MotorActivo && combustible != null)
            combustible.Consumir(dt * Potencia);
    }

    void ActualizarCabeceo(float pedido, float velocidad, float trayectoria, float dt)
    {
        if (EnTierra)
        {
            // Rodando: el morro solo se levanta cuando hay velocidad de rotación.
            if (pedido > 0f && velocidad >= velocidadRotacion)
                cabeceo += pedido * velocidadCabeceo * dt;
            else
                cabeceo = Mathf.MoveTowards(cabeceo, 0f, velocidadCabeceo * dt);

            cabeceo = Mathf.Clamp(cabeceo, 0f, cabeceoMaximoEnTierra);
            return;
        }

        // En el aire los mandos dependen de la velocidad del aire sobre las superficies.
        float autoridad = Mathf.Clamp01(velocidad / velocidadControl);
        cabeceo += pedido * velocidadCabeceo * autoridad * dt;

        // Con los mandos sueltos el morro tiende a seguir la trayectoria.
        float objetivo = trayectoria + anguloDeAtaqueCrucero;
        float peso = 1f - Mathf.Abs(pedido);
        cabeceo += Mathf.DeltaAngle(cabeceo, objetivo) * estabilidadCabeceo * autoridad * peso * dt;

        // En pérdida el ala deja de sostener y el morro se hunde: hay que bajarlo para recuperar.
        if (EnPerdida)
            cabeceo -= caidaMorroEnPerdida * dt;

        cabeceo = Mathf.Clamp(cabeceo, cabeceoMinimo, cabeceoMaximo);
    }

    float CoeficienteDeSustentacion(float ataque)
    {
        float abs = Mathf.Abs(ataque);
        if (abs <= anguloDePerdida)
            return ataque / anguloDePerdida;

        // Pasado el ángulo crítico la sustentación se desploma.
        float caida = Mathf.Clamp01((abs - anguloDePerdida) / 10f);
        return Mathf.Sign(ataque) * Mathf.Lerp(1f, 0.25f, caida);
    }

    void OnCollisionEnter(Collision collision)
    {
        MarcarContactoConSuelo(collision);
        CancelarLooping();

        if (velocidadAterrizajeBrusco <= 0f || colisiones == null || collision.contactCount == 0)
            return;

        float contraSuperficie = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, collision.GetContact(0).normal));
        if (contraSuperficie >= velocidadAterrizajeBrusco)
            colisiones.RegistrarImpacto(TipoColision.Peligrosa, collision.gameObject);
    }

    void OnCollisionStay(Collision collision)
    {
        MarcarContactoConSuelo(collision);
    }

    void MarcarContactoConSuelo(Collision collision)
    {
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y * Signo > 0.6f)
            {
                contactoSuelo = true;
                return;
            }
        }
    }
}
