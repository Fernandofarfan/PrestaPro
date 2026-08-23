using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Moq;
using PrestaPro.DTOs;
using PrestaPro.Models;
using PrestaPro.Security;
using PrestaPro.Services.Implementations;
using PrestaPro.Services.Interfaces;
using Xunit;

namespace PrestaPro.Tests
{
    public class PrestamoServiceTests
    {
        private PrestaProContext GetInMemoryContext(string dbName)
        {
            var options = new DbContextOptionsBuilder<PrestaProContext>()
                .UseInMemoryDatabase(databaseName: dbName)
                .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
                .Options;
            return new PrestaProContext(options);
        }

        [Fact]
        public async Task PostPrestamo_ThrowsArgumentException_WhenBorrowerBelongsToAnotherLender()
        {
            var db = GetInMemoryContext("TestBorrowerIsolationDb");
            
            var prestatarioOtro = new Prestatario
            {
                Dni = 88888888,
                Nombre = "Carlos",
                Apellido = "Gomez",
                IdPrestamista = 2,
                EsActivo = true
            };
            db.Prestatarios.Add(prestatarioOtro);
            await db.SaveChangesAsync();

            var mockMapper = new Mock<IMapper>();
            var mockCalculadora = new Mock<ICalculadoraService>();
            var mockPrestamista = new Mock<IPrestamistaService>();
            var mockUser = new Mock<ICurrentUserService>();

            mockPrestamista.Setup(p => p.ObtenerIdUsuarioLogueado(It.IsAny<CancellationToken>())).ReturnsAsync(1);
            mockUser.Setup(u => u.PrestamistaId).Returns(1);
            mockUser.Setup(u => u.TenantId).Returns(1);

            var service = new PrestamoService(db, mockMapper.Object, mockCalculadora.Object, mockPrestamista.Object, mockUser.Object);

            var nuevoPrestamo = new PrestamoDTO
            {
                DniPrestatario = 88888888,
                NombrePrestatario = "Carlos Gomez",
                MontoOtorgado = 50000,
                CantidadCtas = 6,
                TasaInteres = 10,
                IdSistAmortizacion = 1,
                FechaOtorgamiento = DateTime.Today,
                Fec1erVto = DateTime.Today.AddMonths(1),
                IdEstado = 1
            };

            var ex = await Assert.ThrowsAsync<ArgumentException>(() => service.PostPrestamo(nuevoPrestamo));
            Assert.Contains("no pertenece a su cartera", ex.Message);
        }

        [Fact]
        public async Task GetAll_OnlyReturnsLoansOfCurrentLender()
        {
            var db = GetInMemoryContext("TestGetAllIsolationDb");
            
            var prestatario1 = new Prestatario { Dni = 11111111, Nombre = "Prestatario 1", Apellido = "Test", IdPrestamista = 1, EsActivo = true };
            var prestatario2 = new Prestatario { Dni = 22222222, Nombre = "Prestatario 2", Apellido = "Test", IdPrestamista = 2, EsActivo = true };
            db.Prestatarios.AddRange(prestatario1, prestatario2);

            var prestamoLender1 = new Prestamo
            {
                IdPrestamo = 101,
                IdPrestamista = 1,
                DniPrestatario = 11111111,
                MontoOtorgado = 20000,
                FechaOtorgamiento = DateTime.Today,
                IdEstado = 1
            };
            var prestamoLender2 = new Prestamo
            {
                IdPrestamo = 102,
                IdPrestamista = 2,
                DniPrestatario = 22222222,
                MontoOtorgado = 30000,
                FechaOtorgamiento = DateTime.Today,
                IdEstado = 1
            };

            db.Prestamos.AddRange(prestamoLender1, prestamoLender2);
            await db.SaveChangesAsync();

            var mockMapper = new Mock<IMapper>();
            mockMapper.Setup(m => m.Map<List<PrestamoDTO>>(It.IsAny<List<Prestamo>>()))
                      .Returns((List<Prestamo> src) => src.ConvertAll(p => new PrestamoDTO { IdPrestamo = p.IdPrestamo, MontoOtorgado = p.MontoOtorgado, NombrePrestatario = "Test" }));

            var mockCalculadora = new Mock<ICalculadoraService>();
            var mockPrestamista = new Mock<IPrestamistaService>();
            var mockUser = new Mock<ICurrentUserService>();
            mockUser.Setup(u => u.PrestamistaId).Returns(1);
            mockUser.Setup(u => u.TenantId).Returns(1);

            var service = new PrestamoService(db, mockMapper.Object, mockCalculadora.Object, mockPrestamista.Object, mockUser.Object);

            var resultado = await service.GetAll();

            Assert.Single(resultado);
            Assert.Equal(101, resultado[0].IdPrestamo);
        }

        [Fact]
        public async Task PostPrestamo_ReturnsCreatedLoanWithId_WhenValid()
        {
            var db = GetInMemoryContext("TestCreateLoanDb");
            
            var prestatario = new Prestatario { Dni = 33333333, Nombre = "Juan", Apellido = "Perez", IdPrestamista = 1, EsActivo = true };
            db.Prestatarios.Add(prestatario);
            await db.SaveChangesAsync();

            var mockMapper = new Mock<IMapper>();
            mockMapper.Setup(m => m.Map<Prestamo>(It.IsAny<PrestamoDTO>()))
                      .Returns((PrestamoDTO dto) => new Prestamo
                      {
                          DniPrestatario = dto.DniPrestatario,
                          MontoOtorgado = dto.MontoOtorgado,
                          CantidadCtas = dto.CantidadCtas,
                          TasaInteres = dto.TasaInteres,
                          IdSistAmortizacion = dto.IdSistAmortizacion,
                          FechaOtorgamiento = dto.FechaOtorgamiento,
                          Fec1erVto = dto.Fec1erVto,
                          IdEstado = dto.IdEstado,
                          FrecuenciaPago = dto.FrecuenciaPago
                      });

            var calculadora = new CalculadoraService();
            var mockPrestamista = new Mock<IPrestamistaService>();
            var mockUser = new Mock<ICurrentUserService>();

            mockPrestamista.Setup(p => p.ObtenerIdUsuarioLogueado(It.IsAny<CancellationToken>())).ReturnsAsync(1);
            mockUser.Setup(u => u.PrestamistaId).Returns(1);
            mockUser.Setup(u => u.TenantId).Returns(1);

            var service = new PrestamoService(db, mockMapper.Object, calculadora, mockPrestamista.Object, mockUser.Object);

            var nuevoPrestamo = new PrestamoDTO
            {
                DniPrestatario = 33333333,
                NombrePrestatario = "Juan Perez",
                MontoOtorgado = 100000,
                CantidadCtas = 12,
                TasaInteres = 5,
                IdSistAmortizacion = 1,
                FechaOtorgamiento = DateTime.Today,
                Fec1erVto = DateTime.Today.AddMonths(1),
                IdEstado = 1,
                FrecuenciaPago = 1
            };

            var creado = await service.PostPrestamo(nuevoPrestamo);

            Assert.NotNull(creado);
            Assert.True(creado.IdPrestamo > 0);
            Assert.Equal(33333333, creado.DniPrestatario);
        }

        [Fact]
        public async Task GetPrestamosByDni_ReturnsOnlyLoansForSpecificBorrower()
        {
            var db = GetInMemoryContext("TestGetPrestamosByDniDb");

            var prestatarioA = new Prestatario { Dni = 44444444, Nombre = "Ana", Apellido = "Lopez", IdPrestamista = 1, EsActivo = true };
            var prestatarioB = new Prestatario { Dni = 55555555, Nombre = "Beto", Apellido = "Diaz", IdPrestamista = 1, EsActivo = true };
            db.Prestatarios.AddRange(prestatarioA, prestatarioB);

            var prestamoA1 = new Prestamo { IdPrestamo = 201, IdPrestamista = 1, DniPrestatario = 44444444, MontoOtorgado = 10000, IdEstado = 1 };
            var prestamoA2 = new Prestamo { IdPrestamo = 202, IdPrestamista = 1, DniPrestatario = 44444444, MontoOtorgado = 15000, IdEstado = 1 };
            var prestamoB1 = new Prestamo { IdPrestamo = 203, IdPrestamista = 1, DniPrestatario = 55555555, MontoOtorgado = 20000, IdEstado = 1 };
            db.Prestamos.AddRange(prestamoA1, prestamoA2, prestamoB1);
            await db.SaveChangesAsync();

            var mockMapper = new Mock<IMapper>();
            mockMapper.Setup(m => m.Map<List<PrestamoDTO>>(It.IsAny<List<Prestamo>>()))
                      .Returns((List<Prestamo> src) => src.ConvertAll(p => new PrestamoDTO { IdPrestamo = p.IdPrestamo, DniPrestatario = p.DniPrestatario, NombrePrestatario = "Test" }));

            var mockCalculadora = new Mock<ICalculadoraService>();
            var mockPrestamista = new Mock<IPrestamistaService>();
            var mockUser = new Mock<ICurrentUserService>();
            mockUser.Setup(u => u.TenantId).Returns(1);

            var service = new PrestamoService(db, mockMapper.Object, mockCalculadora.Object, mockPrestamista.Object, mockUser.Object);

            var prestamosAna = await service.GetPrestamosByDni(44444444);

            Assert.Equal(2, prestamosAna.Count);
            Assert.All(prestamosAna, p => Assert.Equal(44444444, p.DniPrestatario));
        }
    }
}
