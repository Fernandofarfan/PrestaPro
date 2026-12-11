using Microsoft.EntityFrameworkCore;
using PrestaPro.Models;
using PrestaPro.Security;

namespace PrestaPro.Data
{
    public static class DbInitializer
    {
        public static IReadOnlyList<string> Initialize(PrestaProContext context, bool seedDemoData = true)
        {
            context.Database.EnsureCreated();
            var cambiosEsquema = SchemaSynchronizer.SincronizarEsquema(context).ToList();
            cambiosEsquema.AddRange(MigracionPrestatariosMultiEmpresa.Ejecutar(context));

            SeedLookups(context);
            if (seedDemoData)
            {
                SeedDemoData(context);
            }

            return cambiosEsquema;
        }

        public static void EnsureSuperAdmin(PrestaProContext context, string? usuario, string? contrasenia, string? correo = null)
        {
            if (string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(contrasenia)) return;

            var nombreUsuario = usuario.Trim();
            var superAdmin = context.Prestamistas.FirstOrDefault(p => p.Usuario == nombreUsuario);
            if (superAdmin == null)
            {
                superAdmin = new Prestamista
                {
                    Usuario = nombreUsuario,
                    ContraseniaHash = PasswordHasher.Hash(contrasenia),
                    Nombre = "Super",
                    Apellido = "Admin",
                    Correo = string.IsNullOrWhiteSpace(correo) ? null : correo.Trim(),
                    EsActivo = true
                };
                context.Prestamistas.Add(superAdmin);
                context.SaveChanges();
                superAdmin.EmpresaId = superAdmin.Id;
            }

            superAdmin.Rol = "SuperAdmin";
            superAdmin.EsActivo = true;
            context.SaveChanges();
        }

        public static void SeedLookups(PrestaProContext context)
        {
            if (!context.EstadosPrestamos.Any())
            {
                context.EstadosPrestamos.AddRange(
                    new EstadosPrestamo { IdEstado = 1, Descripcion = "Activo" },
                    new EstadosPrestamo { IdEstado = 2, Descripcion = "Finalizado" },
                    new EstadosPrestamo { IdEstado = 3, Descripcion = "Eliminado" },
                    new EstadosPrestamo { IdEstado = 4, Descripcion = "Archivado" },
                    new EstadosPrestamo { IdEstado = 5, Descripcion = "Refinanciado" }
                );
            }

            if (!context.EstadosCuotas.Any())
            {
                context.EstadosCuotas.AddRange(
                    new EstadosCuota { IdEstado = 1, Descripcion = "Pendiente" },
                    new EstadosCuota { IdEstado = 2, Descripcion = "Saldada" },
                    new EstadosCuota { IdEstado = 3, Descripcion = "Vencida" },
                    new EstadosCuota { IdEstado = 4, Descripcion = "Reprogramada" }
                );
            }

            if (!context.SistAmortizacions.Any())
            {
                context.SistAmortizacions.AddRange(
                    new SistAmortizacion { IdSistAmortizacion = 1, Descripcion = "Francés" },
                    new SistAmortizacion { IdSistAmortizacion = 2, Descripcion = "Alemán" },
                    new SistAmortizacion { IdSistAmortizacion = 3, Descripcion = "Americano" },
                    new SistAmortizacion { IdSistAmortizacion = 4, Descripcion = "Tasa Fija" }
                );
            }

            if (!context.MediosDePagos.Any())
            {
                context.MediosDePagos.AddRange(
                    new MediosDePago { IdMedioPago = 1, Descripcion = "Efectivo", Moneda = "ARS" },
                    new MediosDePago { IdMedioPago = 2, Descripcion = "Transferencia", Moneda = "ARS" },
                    new MediosDePago { IdMedioPago = 3, Descripcion = "Depósito", Moneda = "ARS" }
                );
            }
            context.SaveChanges();
        }

        public static void SeedDemoData(PrestaProContext context)
        {
            SeedUsers(context);
            SeedGarantes(context);
            SeedPrestatarios(context);
            SeedPrestamos(context);
            SeedCajaYNotificaciones(context);
        }

        private static void SeedUsers(PrestaProContext context)
        {
            var demoUser = context.Prestamistas.FirstOrDefault(p => p.Usuario == "demo");
            if (demoUser == null)
            {
                demoUser = new Prestamista
                {
                    Usuario = "demo",
                    ContraseniaHash = PasswordHasher.Hash("Password123!"),
                    Nombre = "Fernando",
                    Apellido = "Farfán",
                    Correo = "demo@prestapro.com",
                    NombreFantasia = "PrestaPro Créditos & Finanzas",
                    Cuit = "30-71829384-9",
                    Direccion = "Av. Corrientes 1250, Piso 4, CABA",
                    Telefono = "+54 11 4321-8899",
                    TasaMoraDiaria = 1.0m,
                    DiasGracia = 3,
                    PoliticaCobranza = "Interés diario del 1.0% aplicable pasados 3 días de gracia.",
                    PlanSuscripcion = "Enterprise",
                    EstadoSuscripcion = "Activo",
                    FechaVencimientoSuscripcion = DateTime.UtcNow.AddYears(2),
                    LimiteCreditosActivos = 1000,
                    LimiteEfectivoCobrador = 500000m,
                    EsActivo = true
                };
                context.Prestamistas.Add(demoUser);
            }
            else
            {
                demoUser.NombreFantasia ??= "PrestaPro Créditos & Finanzas";
                demoUser.Cuit ??= "30-71829384-9";
                demoUser.Direccion ??= "Av. Corrientes 1250, Piso 4, CABA";
                demoUser.Telefono ??= "+54 11 4321-8899";
                demoUser.PlanSuscripcion ??= "Enterprise";
                demoUser.EstadoSuscripcion ??= "Activo";
            }

            var adminUser = context.Prestamistas.FirstOrDefault(p => p.Usuario == "admin");
            if (adminUser == null)
            {
                adminUser = new Prestamista
                {
                    Usuario = "admin",
                    ContraseniaHash = PasswordHasher.Hash("Password123!"),
                    Nombre = "Administrador",
                    Apellido = "General",
                    Correo = "admin@prestapro.com",
                    NombreFantasia = "PrestaPro Central Holding",
                    Cuit = "30-99887766-5",
                    Direccion = "Av. del Libertador 6000, CABA",
                    Telefono = "+54 11 5555-0000",
                    TasaMoraDiaria = 1.0m,
                    DiasGracia = 3,
                    PlanSuscripcion = "Enterprise",
                    EstadoSuscripcion = "Activo",
                    FechaVencimientoSuscripcion = DateTime.UtcNow.AddYears(5),
                    LimiteCreditosActivos = 10000,
                    LimiteEfectivoCobrador = 2000000m,
                    EsActivo = true
                };
                context.Prestamistas.Add(adminUser);
            }
            else
            {
                adminUser.NombreFantasia ??= "PrestaPro Central Holding";
                adminUser.Cuit ??= "30-99887766-5";
                adminUser.Direccion ??= "Av. del Libertador 6000, CABA";
                adminUser.Telefono ??= "+54 11 5555-0000";
                adminUser.PlanSuscripcion ??= "Enterprise";
                adminUser.EstadoSuscripcion ??= "Activo";
            }

            context.SaveChanges();
        }

        private static void SeedGarantes(PrestaProContext context)
        {
            if (!context.Garantes.Any())
            {
                var demoId = context.Prestamistas.FirstOrDefault(p => p.Usuario == "demo")?.Id;
                context.Garantes.AddRange(
                    new Garante { Nombre = "Roberto", Apellido = "Sanchez", Telefono = "11111111", Domicilio = "Calle 1", Correo = "roberto@mail.com", EsActivo = true, IdPrestamista = demoId },
                    new Garante { Nombre = "Lucia", Apellido = "Mendez", Telefono = "22222222", Domicilio = "Calle 2", Correo = "lucia@mail.com", EsActivo = true, IdPrestamista = demoId },
                    new Garante { Nombre = "Carlos", Apellido = "Torres", Telefono = "33333333", Domicilio = "Calle 3", Correo = "carlos@mail.com", EsActivo = true, IdPrestamista = demoId }
                );
                context.SaveChanges();
            }
        }

        private static void SeedPrestatarios(PrestaProContext context)
        {
            var prestamistaId = context.Prestamistas.FirstOrDefault(p => p.Usuario == "demo")?.Id ?? 0;
            if (prestamistaId > 0 && !context.Prestatarios.Any(p => p.IdPrestamista == prestamistaId))
            {
                var g1 = context.Garantes.FirstOrDefault(g => g.Nombre == "Roberto");
                var g2 = context.Garantes.FirstOrDefault(g => g.Nombre == "Lucia");
                var g3 = context.Garantes.FirstOrDefault(g => g.Nombre == "Carlos");

                context.Prestatarios.AddRange(
                    new Prestatario { Dni = 10000001, IdPrestamista = prestamistaId, Nombre = "Juan", Apellido = "Perez", Telefono = "1144444444", Domicilio = "Av. Corrientes 1000", Correo = "juan.p@mail.com", EsActivo = true, IdGarante = g1?.IdGarante },
                    new Prestatario { Dni = 10000002, IdPrestamista = prestamistaId, Nombre = "Maria", Apellido = "Gonzalez", Telefono = "1155555555", Domicilio = "Av. Santa Fe 2000", Correo = "maria.g@mail.com", EsActivo = true, IdGarante = g2?.IdGarante },
                    new Prestatario { Dni = 10000003, IdPrestamista = prestamistaId, Nombre = "Pedro", Apellido = "Rodriguez", Telefono = "1166666666", Domicilio = "Calle Florida 500", Correo = "pedro.r@mail.com", EsActivo = true, IdGarante = g3?.IdGarante },
                    new Prestatario { Dni = 10000004, IdPrestamista = prestamistaId, Nombre = "Ana", Apellido = "Fernandez", Telefono = "1177777777", Domicilio = "Av. de Mayo 300", Correo = "ana.f@mail.com", EsActivo = true, IdGarante = g1?.IdGarante },
                    new Prestatario { Dni = 10000005, IdPrestamista = prestamistaId, Nombre = "Diego", Apellido = "Martinez", Telefono = "1188888888", Domicilio = "Av. Rivadavia 5000", Correo = "diego.m@mail.com", EsActivo = true, IdGarante = g2?.IdGarante },
                    new Prestatario { Dni = 10000006, IdPrestamista = prestamistaId, Nombre = "Lionel", Apellido = "Silva", Telefono = "1199999999", Domicilio = "Calle Salta 800", Correo = "lionel.s@mail.com", EsActivo = true, IdGarante = g3?.IdGarante },
                    new Prestatario { Dni = 10000007, IdPrestamista = prestamistaId, Nombre = "Gabriela", Apellido = "Alvarez", Telefono = "1100000001", Domicilio = "Calle Jujuy 300", Correo = "gabriela.a@mail.com", EsActivo = true, IdGarante = g1?.IdGarante },
                    new Prestatario { Dni = 10000008, IdPrestamista = prestamistaId, Nombre = "Ricardo", Apellido = "Diaz", Telefono = "1100000002", Domicilio = "Barrio General Paz", Correo = "ricardo.d@mail.com", EsActivo = true, IdGarante = g2?.IdGarante },
                    new Prestatario { Dni = 10000009, IdPrestamista = prestamistaId, Nombre = "Susana", Apellido = "Lopez", Telefono = "1100000003", Domicilio = "Barrio Centro", Correo = "susana.l@mail.com", EsActivo = true, IdGarante = g3?.IdGarante },
                    new Prestatario { Dni = 10000010, IdPrestamista = prestamistaId, Nombre = "Marta", Apellido = "Ledesma", Telefono = "1100000004", Domicilio = "Av. Colon 1500", Correo = "marta.l@mail.com", EsActivo = true, IdGarante = g1?.IdGarante }
                );
                context.SaveChanges();
            }
        }

        private static void SeedPrestamos(PrestaProContext context)
        {
            var prestamista = context.Prestamistas.FirstOrDefault(p => p.Usuario == "demo");
            if (prestamista == null) return;

            if (context.Prestamos.Any(p => p.IdPrestamista == prestamista.Id)) return;

            var p1 = context.Prestatarios.FirstOrDefault(p => p.Dni == 10000001 && p.IdPrestamista == prestamista.Id);
            if (p1 != null)
            {
                var prestamo1 = new Prestamo
                {
                    DniPrestatario = p1.Dni,
                    IdPrestamista = prestamista.Id,
                    MontoOtorgado = 50000.00m,
                    TasaInteres = 10.00m,
                    CantidadCtas = 6,
                    FechaOtorgamiento = DateTime.Now.AddMonths(-7), // 7 meses atrás
                    Fec1erVto = DateTime.Now.AddMonths(-6),
                    FechaFinEstimada = DateTime.Now.AddMonths(-1),
                    IdEstado = 2, 
                    IdSistAmortizacion = 4, 
                    SaldoRestante = 0.00m
                };
                context.Prestamos.Add(prestamo1);
                context.SaveChanges();

                var cuotasP1 = new List<Cuota>();
                for (int i = 1; i <= 6; i++)
                {
                    cuotasP1.Add(new Cuota 
                    { 
                        IdPrestamo = prestamo1.IdPrestamo, 
                        NroCuota = i, 
                        FecVto = DateTime.Now.AddMonths(-7 + i), 
                        Monto = 10000, 
                        Interes = 1666, 
                        SaldoPendiente = 0, 
                        IdEstado = 2 // Saldada
                    });
                }
                context.Cuotas.AddRange(cuotasP1);
                context.SaveChanges();

                var pagos = new List<Pago>();
                foreach (var c in cuotasP1)
                {
                    pagos.Add(new Pago { IdCuota = c.IdCuota, Monto = 10000, FecPago = c.FecVto.AddDays(-2), IdMedioPago = 1, Estado = "Aprobado", Observaciones = "Pago en termino", Saldo = 0 });
                }
                context.Pagos.AddRange(pagos);
                context.SaveChanges();
            }

            var p2 = context.Prestatarios.FirstOrDefault(p => p.Dni == 10000002 && p.IdPrestamista == prestamista.Id);
            if (p2 != null)
            {
                var prestamo2 = new Prestamo
                {
                    DniPrestatario = p2.Dni,
                    IdPrestamista = prestamista.Id,
                    MontoOtorgado = 120000.00m,
                    TasaInteres = 5.00m,
                    CantidadCtas = 12,
                    FechaOtorgamiento = DateTime.Now.AddMonths(-4),
                    Fec1erVto = DateTime.Now.AddMonths(-3),
                    FechaFinEstimada = DateTime.Now.AddMonths(8),
                    IdEstado = 1, // Activo
                    IdSistAmortizacion = 1, // Frances
                    SaldoRestante = 80000.00m
                };
                context.Prestamos.Add(prestamo2);
                context.SaveChanges();

                var cuotasP2 = new List<Cuota>();
                for (int i = 1; i <= 12; i++)
                {
                    bool pagada = i <= 4;
                    cuotasP2.Add(new Cuota 
                    { 
                        IdPrestamo = prestamo2.IdPrestamo, 
                        NroCuota = i, 
                        FecVto = DateTime.Now.AddMonths(-4 + i), 
                        Monto = 10000 + (12-i)*100, // Variación simulada sistema francés
                        Interes = 500, 
                        SaldoPendiente = pagada ? 0 : 10000 + (12-i)*100, 
                        IdEstado = pagada ? 2 : 1 // Saldada o Pendiente
                    });
                }
                context.Cuotas.AddRange(cuotasP2);
                context.SaveChanges();

                var pagos2 = new List<Pago>();
                foreach (var c in cuotasP2.Where(c => c.IdEstado == 2))
                {
                    pagos2.Add(new Pago { IdCuota = c.IdCuota, Monto = c.Monto, FecPago = c.FecVto.AddDays(-1), IdMedioPago = 2, Estado = "Aprobado", Observaciones = "Transferencia", Saldo = 0 });
                }
                context.Pagos.AddRange(pagos2);
                context.SaveChanges();
            }

            var p3 = context.Prestatarios.FirstOrDefault(p => p.Dni == 10000006 && p.IdPrestamista == prestamista.Id);
            if (p3 != null)
            {
                var prestamo3 = new Prestamo
                {
                    DniPrestatario = p3.Dni,
                    IdPrestamista = prestamista.Id,
                    MontoOtorgado = 500000.00m,
                    TasaInteres = 15.00m,
                    CantidadCtas = 24,
                    FechaOtorgamiento = DateTime.Now.AddDays(-10),
                    Fec1erVto = DateTime.Now.AddDays(20),
                    FechaFinEstimada = DateTime.Now.AddMonths(24),
                    IdEstado = 1, // Activo
                    IdSistAmortizacion = 2, // Aleman
                    SaldoRestante = 500000.00m
                };
                context.Prestamos.Add(prestamo3);
                context.SaveChanges();

                var cuotasP3 = new List<Cuota>();
                for (int i = 1; i <= 24; i++)
                {
                    cuotasP3.Add(new Cuota 
                    { 
                        IdPrestamo = prestamo3.IdPrestamo, 
                        NroCuota = i, 
                        FecVto = DateTime.Now.AddDays(20).AddMonths(i-1), 
                        Monto = 25000, 
                        Interes = 2000, 
                        SaldoPendiente = 25000, 
                        IdEstado = 1 // Pendiente
                    });
                }
                context.Cuotas.AddRange(cuotasP3);
                context.SaveChanges();
            }

            var p4 = context.Prestatarios.FirstOrDefault(p => p.Dni == 10000005 && p.IdPrestamista == prestamista.Id);
            if (p4 != null)
            {
                var prestamo4 = new Prestamo
                {
                    DniPrestatario = p4.Dni,
                    IdPrestamista = prestamista.Id,
                    MontoOtorgado = 200000.00m,
                    TasaInteres = 12.00m,
                    CantidadCtas = 10,
                    FechaOtorgamiento = DateTime.Now.AddMonths(-5),
                    Fec1erVto = DateTime.Now.AddMonths(-4),
                    FechaFinEstimada = DateTime.Now.AddMonths(5),
                    IdEstado = 1, // Activo pero con deuda
                    IdSistAmortizacion = 4, 
                    SaldoRestante = 120000.00m
                };
                context.Prestamos.Add(prestamo4);
                context.SaveChanges();

                var cuotasP4 = new List<Cuota>();
                for (int i = 1; i <= 10; i++)
                {
                    int estado = 1; // Pendiente
                    decimal saldo = 20000;
                    
                    if (i <= 3) { estado = 2; saldo = 0; } // Saldada
                    else if (i == 4) { estado = 3; saldo = 20000; } // Vencida

                    cuotasP4.Add(new Cuota 
                    { 
                        IdPrestamo = prestamo4.IdPrestamo, 
                        NroCuota = i, 
                        FecVto = DateTime.Now.AddMonths(-5 + i), 
                        Monto = 20000, 
                        Interes = 2400, 
                        SaldoPendiente = saldo, 
                        IdEstado = estado
                    });
                }
                context.Cuotas.AddRange(cuotasP4);
                context.SaveChanges();

                var pagos4 = new List<Pago>();
                foreach (var c in cuotasP4.Where(c => c.IdEstado == 2))
                {
                    pagos4.Add(new Pago { IdCuota = c.IdCuota, Monto = c.Monto, FecPago = c.FecVto, IdMedioPago = 3, Estado = "Aprobado", Observaciones = "Deposito", Saldo = 0 });
                }
                context.Pagos.AddRange(pagos4);
                context.SaveChanges();
            }

            var p5 = context.Prestatarios.FirstOrDefault(p => p.Dni == 10000003 && p.IdPrestamista == prestamista.Id);
            if (p5 != null)
            {
                var prestamo5 = new Prestamo
                {
                    DniPrestatario = p5.Dni,
                    IdPrestamista = prestamista.Id,
                    MontoOtorgado = 80000.00m,
                    TasaInteres = 8.00m,
                    CantidadCtas = 6,
                    FechaOtorgamiento = DateTime.Now.AddMonths(-1),
                    Fec1erVto = DateTime.Now.AddDays(9), // Cae en semana 2
                    FechaFinEstimada = DateTime.Now.AddMonths(5),
                    IdEstado = 1,
                    IdSistAmortizacion = 1,
                    SaldoRestante = 80000.00m
                };
                context.Prestamos.Add(prestamo5);
                context.SaveChanges();

                var cuotasP5 = new List<Cuota>();
                for (int i = 1; i <= 6; i++)
                {
                    cuotasP5.Add(new Cuota 
                    { 
                        IdPrestamo = prestamo5.IdPrestamo, 
                        NroCuota = i, 
                        FecVto = DateTime.Now.AddDays(9).AddMonths(i-1), 
                        Monto = 15000, 
                        Interes = 1200, 
                        SaldoPendiente = 15000, 
                        IdEstado = 1 // Pendiente
                    });
                }
                context.Cuotas.AddRange(cuotasP5);
            }

            var p6 = context.Prestatarios.FirstOrDefault(p => p.Dni == 10000004 && p.IdPrestamista == prestamista.Id);
            if (p6 != null)
            {
                var prestamo6 = new Prestamo
                {
                    DniPrestatario = p6.Dni,
                    IdPrestamista = prestamista.Id,
                    MontoOtorgado = 150000.00m,
                    TasaInteres = 9.00m,
                    CantidadCtas = 12,
                    FechaOtorgamiento = DateTime.Now.AddMonths(-2),
                    Fec1erVto = DateTime.Now.AddMonths(-1), // Ya pagó una
                    FechaFinEstimada = DateTime.Now.AddMonths(10),
                    IdEstado = 1,
                    IdSistAmortizacion = 1,
                    SaldoRestante = 140000.00m
                };
                context.Prestamos.Add(prestamo6);
                context.SaveChanges();

                var cuotasP6 = new List<Cuota>();
                for (int i = 1; i <= 12; i++)
                {
                    var fechaVto = i == 1 ? DateTime.Now.AddMonths(-1) : DateTime.Now.AddDays(16).AddMonths(i-2);
                    
                    cuotasP6.Add(new Cuota 
                    { 
                        IdPrestamo = prestamo6.IdPrestamo, 
                        NroCuota = i, 
                        FecVto = fechaVto, 
                        Monto = 18000, 
                        Interes = 1500, 
                        SaldoPendiente = i == 1 ? 0 : 18000, 
                        IdEstado = i == 1 ? 2 : 1 
                    });
                }
                context.Cuotas.AddRange(cuotasP6);
                context.SaveChanges();
                
                context.Pagos.Add(new Pago { IdCuota = cuotasP6[0].IdCuota, Monto = 18000, FecPago = DateTime.Now.AddMonths(-1).AddDays(-2), IdMedioPago = 1, Estado = "Aprobado", Observaciones = "Pago inicial", Saldo = 0 });
                context.SaveChanges();
            }

            var p7 = context.Prestatarios.FirstOrDefault(p => p.Dni == 10000007 && p.IdPrestamista == prestamista.Id);
            if (p7 != null)
            {
                var prestamo7 = new Prestamo
                {
                    DniPrestatario = p7.Dni,
                    IdPrestamista = prestamista.Id,
                    MontoOtorgado = 300000.00m,
                    TasaInteres = 7.00m,
                    CantidadCtas = 18,
                    FechaOtorgamiento = DateTime.Now.AddDays(-5),
                    Fec1erVto = DateTime.Now.AddDays(25), // Semana 4
                    FechaFinEstimada = DateTime.Now.AddMonths(18),
                    IdEstado = 1,
                    IdSistAmortizacion = 2,
                    SaldoRestante = 300000.00m
                };
                context.Prestamos.Add(prestamo7);
                context.SaveChanges();

                var cuotasP7 = new List<Cuota>();
                for (int i = 1; i <= 18; i++)
                {
                    cuotasP7.Add(new Cuota 
                    { 
                        IdPrestamo = prestamo7.IdPrestamo, 
                        NroCuota = i, 
                        FecVto = DateTime.Now.AddDays(25).AddMonths(i-1), 
                        Monto = 22000, 
                        Interes = 1800, 
                        SaldoPendiente = 22000, 
                        IdEstado = 1 
                    });
                }
                context.Cuotas.AddRange(cuotasP7);
            }

            var p8 = context.Prestatarios.FirstOrDefault(p => p.Dni == 10000008 && p.IdPrestamista == prestamista.Id);
            if (p8 != null)
            {
                var prestamo8 = new Prestamo
                {
                    DniPrestatario = p8.Dni,
                    IdPrestamista = prestamista.Id,
                    MontoOtorgado = 40000.00m,
                    TasaInteres = 20.00m,
                    CantidadCtas = 4,
                    FechaOtorgamiento = DateTime.Now.AddDays(-2),
                    Fec1erVto = DateTime.Now.AddDays(12), // Semana 2
                    FechaFinEstimada = DateTime.Now.AddDays(60),
                    IdEstado = 1,
                    IdSistAmortizacion = 4,
                    SaldoRestante = 40000.00m
                };
                context.Prestamos.Add(prestamo8);
                context.SaveChanges();

                var cuotasP8 = new List<Cuota>();
                for (int i = 1; i <= 4; i++)
                {
                    cuotasP8.Add(new Cuota 
                    { 
                        IdPrestamo = prestamo8.IdPrestamo, 
                        NroCuota = i, 
                        FecVto = DateTime.Now.AddDays(12 + (i-1)*15), 
                        Monto = 12000, 
                        Interes = 2000, 
                        SaldoPendiente = 12000, 
                        IdEstado = 1 
                    });
                }
                context.Cuotas.AddRange(cuotasP8);
            }

            var p9 = context.Prestatarios.FirstOrDefault(p => p.Dni == 10000009 && p.IdPrestamista == prestamista.Id);
            if (p9 != null)
            {
                var prestamo9 = new Prestamo
                {
                    DniPrestatario = p9.Dni,
                    IdPrestamista = prestamista.Id,
                    MontoOtorgado = 25000.00m,
                    TasaInteres = 10.00m,
                    CantidadCtas = 3,
                    FechaOtorgamiento = DateTime.Now.AddMonths(-1),
                    Fec1erVto = DateTime.Now.AddDays(5),
                    FechaFinEstimada = DateTime.Now.AddMonths(2),
                    IdEstado = 1,
                    IdSistAmortizacion = 4,
                    SaldoRestante = 18000.00m
                };
                context.Prestamos.Add(prestamo9);
                context.SaveChanges();

                var cuotasP9 = new List<Cuota>();
                for (int i = 1; i <= 3; i++)
                {
                    cuotasP9.Add(new Cuota 
                    { 
                        IdPrestamo = prestamo9.IdPrestamo, 
                        NroCuota = i, 
                        FecVto = DateTime.Now.AddDays(5).AddMonths(i-1), 
                        Monto = 9000, 
                        Interes = 800, 
                        SaldoPendiente = 9000, 
                        IdEstado = 1 
                    });
                }
                context.Cuotas.AddRange(cuotasP9);
            }

            var p10 = context.Prestatarios.FirstOrDefault(p => p.Dni == 10000010 && p.IdPrestamista == prestamista.Id);
            if (p10 != null)
            {
                var prestamo10 = new Prestamo
                {
                    DniPrestatario = p10.Dni,
                    IdPrestamista = prestamista.Id,
                    MontoOtorgado = 1000000.00m,
                    TasaInteres = 5.00m,
                    CantidadCtas = 12,
                    FechaOtorgamiento = DateTime.Now.AddMonths(-2),
                    Fec1erVto = DateTime.Now.AddMonths(-1),
                    FechaFinEstimada = DateTime.Now.AddMonths(10),
                    IdEstado = 1,
                    IdSistAmortizacion = 1,
                    SaldoRestante = 920000.00m
                };
                context.Prestamos.Add(prestamo10);
                context.SaveChanges();

                var cuotasP10 = new List<Cuota>();
                for (int i = 1; i <= 12; i++)
                {
                    var pagada = i == 1;
                    cuotasP10.Add(new Cuota 
                    { 
                        IdPrestamo = prestamo10.IdPrestamo, 
                        NroCuota = i, 
                        FecVto = DateTime.Now.AddMonths(-1).AddMonths(i-1), 
                        Monto = 90000, 
                        Interes = 5000, 
                        SaldoPendiente = pagada ? 0 : 90000, 
                        IdEstado = pagada ? 2 : 1 
                    });
                }
                context.Cuotas.AddRange(cuotasP10);
                context.SaveChanges();
                
                context.Pagos.Add(new Pago { IdCuota = cuotasP10[0].IdCuota, Monto = 90000, FecPago = DateTime.Now.AddMonths(-1), IdMedioPago = 2, Estado = "Aprobado", Observaciones = "Transferencia", Saldo = 0 });
                context.SaveChanges();
            }

             var p1_extra = context.Prestatarios.FirstOrDefault(p => p.Dni == 10000001 && p.IdPrestamista == prestamista.Id);
            if (p1_extra != null)
            {
                var prestamo11 = new Prestamo
                {
                    DniPrestatario = p1_extra.Dni,
                    IdPrestamista = prestamista.Id,
                    MontoOtorgado = 30000.00m,
                    TasaInteres = 10.00m,
                    CantidadCtas = 3,
                    FechaOtorgamiento = DateTime.Now.AddMonths(-10),
                    Fec1erVto = DateTime.Now.AddMonths(-9),
                    FechaFinEstimada = DateTime.Now.AddMonths(-6),
                    IdEstado = 2,
                    IdSistAmortizacion = 4,
                    SaldoRestante = 0.00m
                };
                context.Prestamos.Add(prestamo11);
                context.SaveChanges();

                var cuotasP11 = new List<Cuota>();
                for (int i = 1; i <= 3; i++)
                {
                    cuotasP11.Add(new Cuota 
                    { 
                        IdPrestamo = prestamo11.IdPrestamo, 
                        NroCuota = i, 
                        FecVto = DateTime.Now.AddMonths(-10 + i), 
                        Monto = 11000, 
                        Interes = 1000, 
                        SaldoPendiente = 0, 
                        IdEstado = 2 
                    });
                }
                context.Cuotas.AddRange(cuotasP11);
                context.SaveChanges();

                foreach (var c in cuotasP11)
                {
                    context.Pagos.Add(new Pago { IdCuota = c.IdCuota, Monto = 11000, FecPago = c.FecVto, IdMedioPago = 1, Estado = "Aprobado", Observaciones = "Pago OK", Saldo = 0 });
                }
                context.SaveChanges();
            }

            var p2_extra = context.Prestatarios.FirstOrDefault(p => p.Dni == 10000002 && p.IdPrestamista == prestamista.Id);
            if (p2_extra != null)
            {
                var prestamo12 = new Prestamo
                {
                    DniPrestatario = p2_extra.Dni,
                    IdPrestamista = prestamista.Id,
                    MontoOtorgado = 15000.00m,
                    TasaInteres = 5.00m,
                    CantidadCtas = 2,
                    FechaOtorgamiento = DateTime.Now.AddDays(-15),
                    Fec1erVto = DateTime.Now.AddDays(15),
                    FechaFinEstimada = DateTime.Now.AddMonths(2),
                    IdEstado = 1,
                    IdSistAmortizacion = 4,
                    SaldoRestante = 15000.00m
                };
                context.Prestamos.Add(prestamo12);
                context.SaveChanges();

                var cuotasP12 = new List<Cuota>();
                for (int i = 1; i <= 2; i++)
                {
                    cuotasP12.Add(new Cuota 
                    { 
                        IdPrestamo = prestamo12.IdPrestamo, 
                        NroCuota = i, 
                        FecVto = DateTime.Now.AddDays(15).AddMonths(i-1), 
                        Monto = 8000, 
                        Interes = 500, 
                        SaldoPendiente = 8000, 
                        IdEstado = 1 
                    });
                }
                context.Cuotas.AddRange(cuotasP12);
            }
            context.SaveChanges();
        }

        private static void SeedCajaYNotificaciones(PrestaProContext context)
        {
            var prestamistas = context.Prestamistas.ToList();
            foreach (var p in prestamistas)
            {
                if (!context.CajaMovimientos.Any(m => m.IdPrestamista == p.Id))
                {
                    var movimientos = new List<CajaMovimiento>
                    {
                        new CajaMovimiento
                        {
                            IdPrestamista = p.Id,
                            Fecha = DateTime.Today.AddMonths(-3),
                            Tipo = "Ingreso",
                            Concepto = "Aporte Inicial de Capital de Socios (Efectivo)",
                            Monto = 5000000.00m,
                            MedioPago = "Efectivo",
                            Observaciones = "Constitución de fondo operativo para colocación crediticia",
                            FechaCreacion = DateTime.UtcNow.AddMonths(-3)
                        },
                        new CajaMovimiento
                        {
                            IdPrestamista = p.Id,
                            Fecha = DateTime.Today.AddMonths(-3),
                            Tipo = "Ingreso",
                            Concepto = "Aporte de Capital Cta Bancaria Santander",
                            Monto = 3000000.00m,
                            MedioPago = "Transferencia Bancaria",
                            Observaciones = "Fondo de reserva bancario para préstamos mayores",
                            FechaCreacion = DateTime.UtcNow.AddMonths(-3)
                        },
                        new CajaMovimiento
                        {
                            IdPrestamista = p.Id,
                            Fecha = DateTime.Today.AddMonths(-2),
                            Tipo = "Egreso",
                            Concepto = "Gasto Operativo - Alquiler de Oficina Comercial",
                            Monto = 350000.00m,
                            MedioPago = "Efectivo",
                            Observaciones = "Pago mensual local comercial",
                            FechaCreacion = DateTime.UtcNow.AddMonths(-2)
                        },
                        new CajaMovimiento
                        {
                            IdPrestamista = p.Id,
                            Fecha = DateTime.Today.AddMonths(-1),
                            Tipo = "Egreso",
                            Concepto = "Gasto Operativo - Servicios de Internet y Telefonía",
                            Monto = 45000.00m,
                            MedioPago = "Transferencia Bancaria",
                            Observaciones = "Servicio comercial de conectividad",
                            FechaCreacion = DateTime.UtcNow.AddMonths(-1)
                        },
                        new CajaMovimiento
                        {
                            IdPrestamista = p.Id,
                            Fecha = DateTime.Today.AddDays(-15),
                            Tipo = "Ingreso",
                            Concepto = "Cobranza Cuota Extra - Liquidación Parcial",
                            Monto = 65000.00m,
                            MedioPago = "Efectivo",
                            Observaciones = "Pago recibido en mostrador",
                            FechaCreacion = DateTime.UtcNow.AddDays(-15)
                        },
                        new CajaMovimiento
                        {
                            IdPrestamista = p.Id,
                            Fecha = DateTime.Today,
                            Tipo = "Ingreso",
                            Concepto = "Cobro Cuota #1 - Juan Perez",
                            Monto = 10000.00m,
                            MedioPago = "Efectivo",
                            Observaciones = "Cobro en término recibido en caja",
                            FechaCreacion = DateTime.UtcNow
                        }
                    };

                    context.CajaMovimientos.AddRange(movimientos);
                }

                if (!context.CierresCajas.Any(c => c.IdPrestamista == p.Id))
                {
                    var fechaCierreAnterior = DateTime.Today.AddMonths(-1);
                    context.CierresCajas.Add(new CierreCaja
                    {
                        IdPrestamista = p.Id,
                        FechaCierre = fechaCierreAnterior,
                        SaldoInicial = 5000000.00m,
                        TotalIngresos = 65000.00m,
                        TotalEgresos = 350000.00m,
                        SaldoTeoricoSistema = 4715000.00m,
                        SaldoFisicoDeclarado = 4715000.00m,
                        Diferencia = 0m,
                        Estado = "Cerrado",
                        Observaciones = "Cierre mensual anterior auditado y cuadrado sin discrepancias.",
                        FechaCreacion = fechaCierreAnterior.AddHours(20),
                        IdUsuarioCierre = p.Id
                    });
                }

                if (!context.NotificacionLogs.Any(n => n.IdPrestamista == p.Id))
                {
                    context.NotificacionLogs.AddRange(
                        new NotificacionLog
                        {
                            IdPrestamista = p.Id,
                            Fecha = DateTime.UtcNow.AddDays(-2),
                            Dni = 10000002,
                            NombrePrestatario = "Maria Gonzalez",
                            Telefono = "1155555555",
                            Canal = "WhatsApp",
                            TipoPlantilla = "AvisoPreventivo",
                            Mensaje = "👋 Hola Maria Gonzalez, te recordamos desde PrestaPro que tu cuota N° 5 por $10.000,00 vence próximamente. Podes transferir y enviar el comprobante.",
                            Estado = "Enviado",
                            UrlAccion = "https://wa.me/5491155555555"
                        },
                        new NotificacionLog
                        {
                            IdPrestamista = p.Id,
                            Fecha = DateTime.UtcNow.AddDays(-1),
                            Dni = 10000001,
                            NombrePrestatario = "Juan Perez",
                            Telefono = "1144444444",
                            Canal = "WhatsApp",
                            TipoPlantilla = "ConfirmacionRecibo",
                            Mensaje = "✅ ¡Muchas gracias Juan Perez! Confirmamos la recepción de tu pago por $10.000,00. Tu estado de cuenta ha sido actualizado correctamente.",
                            Estado = "Enviado",
                            UrlAccion = "https://wa.me/5491144444444"
                        }
                    );
                }
            }

            context.SaveChanges();
        }
    }
}
