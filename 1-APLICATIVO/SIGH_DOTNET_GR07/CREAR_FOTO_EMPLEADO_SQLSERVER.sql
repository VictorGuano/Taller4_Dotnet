-- SIGH - Hospital General Monster Salud
-- Taller 3: Foto del empleado en ASP.NET Core con SQL Server - Grupo GR07
-- Crea la tabla PEFOT_FOTO (una foto por empleado, relacionada con PEEMP_EMPLE).
-- Opcional: la aplicación ya la crea sola al arrancar (Data/DatosIniciales.cs).
USE bd_monster_gr07;
GO

IF OBJECT_ID(N'PEFOT_FOTO', N'U') IS NULL
CREATE TABLE PEFOT_FOTO (
    PEEMP_CODIGO char(10)       NOT NULL CONSTRAINT PK_PEFOT_FOTO PRIMARY KEY,
    PEFOT_IMAGEN varbinary(max) NOT NULL,
    PEFOT_TIPO   varchar(20)    NOT NULL,
    PEFOT_FECHA  datetime2      NOT NULL,
    CONSTRAINT FK_EMP_FOT FOREIGN KEY (PEEMP_CODIGO) REFERENCES PEEMP_EMPLE (PEEMP_CODIGO)
);
GO
