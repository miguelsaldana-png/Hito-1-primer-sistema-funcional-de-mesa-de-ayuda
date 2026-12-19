-- Mesa de ayuda - Programación III - Script de creación (MySQL 8.0+)
DROP DATABASE IF EXISTS mesa_ayuda;
CREATE DATABASE mesa_ayuda CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;
USE mesa_ayuda;

CREATE TABLE categoria (
  id     INT AUTO_INCREMENT PRIMARY KEY,
  nombre VARCHAR(80) NOT NULL,
  CONSTRAINT uq_categoria_nombre UNIQUE (nombre),
  CONSTRAINT ck_categoria_nombre CHECK (CHAR_LENGTH(TRIM(nombre)) > 0)
);

CREATE TABLE prioridad (
  id     INT PRIMARY KEY,
  nombre VARCHAR(30) NOT NULL UNIQUE,
  orden  TINYINT NOT NULL
);

-- Los roles de cada estado se guardan como datos, no en el código.
CREATE TABLE estado (
  id            INT PRIMARY KEY,
  nombre        VARCHAR(40) NOT NULL UNIQUE,
  es_inicial    BOOLEAN NOT NULL DEFAULT 0,  -- estado con el que nace un ticket
  es_cierre     BOOLEAN NOT NULL DEFAULT 0,  -- estado que representa la resolución
  es_reapertura BOOLEAN NOT NULL DEFAULT 0   -- estado al que vuelve un ticket reabierto
);

CREATE TABLE tecnico (
  id           INT AUTO_INCREMENT PRIMARY KEY,   -- distingue a dos técnicos con el mismo nombre
  nombre       VARCHAR(100) NOT NULL,
  especialidad VARCHAR(100) NOT NULL,
  activo       BOOLEAN NOT NULL DEFAULT 1,
  CONSTRAINT ck_tecnico_nombre CHECK (CHAR_LENGTH(TRIM(nombre)) > 0)
);

CREATE TABLE ticket (
  id             INT AUTO_INCREMENT PRIMARY KEY,
  titulo         VARCHAR(150) NOT NULL,
  descripcion    TEXT NOT NULL,
  categoria_id   INT NOT NULL,
  prioridad_id   INT NOT NULL,
  estado_id      INT NOT NULL,
  tecnico_id     INT NULL,                 -- NULL = sin asignar (un único responsable actual)
  fecha_creacion DATETIME(3) NOT NULL,
  fecha_cierre   DATETIME(3) NULL,         -- cierre vigente; NULL si está abierto o reabierto
  CONSTRAINT fk_ticket_categoria FOREIGN KEY (categoria_id) REFERENCES categoria(id) ON DELETE RESTRICT,
  CONSTRAINT fk_ticket_prioridad FOREIGN KEY (prioridad_id) REFERENCES prioridad(id) ON DELETE RESTRICT,
  CONSTRAINT fk_ticket_estado    FOREIGN KEY (estado_id)    REFERENCES estado(id)    ON DELETE RESTRICT,
  CONSTRAINT fk_ticket_tecnico   FOREIGN KEY (tecnico_id)   REFERENCES tecnico(id)   ON DELETE RESTRICT,
  CONSTRAINT ck_ticket_titulo CHECK (CHAR_LENGTH(TRIM(titulo)) > 0),
  CONSTRAINT ck_ticket_descripcion CHECK (CHAR_LENGTH(TRIM(descripcion)) > 0),
  CONSTRAINT ck_ticket_cierre CHECK (fecha_cierre IS NULL OR fecha_cierre >= fecha_creacion),
  INDEX ix_ticket_estado (estado_id), INDEX ix_ticket_tecnico (tecnico_id), INDEX ix_ticket_categoria (categoria_id)
);

-- Historial: cada fila es un cambio de estado (el alta NO es un cambio).
CREATE TABLE cambio_estado (
  id                 INT AUTO_INCREMENT PRIMARY KEY,
  ticket_id          INT NOT NULL,
  estado_anterior_id INT NULL,
  estado_nuevo_id    INT NOT NULL,
  motivo             VARCHAR(500) NOT NULL,
  fecha_cambio       DATETIME(3) NOT NULL,
  CONSTRAINT fk_cambio_ticket   FOREIGN KEY (ticket_id)          REFERENCES ticket(id) ON DELETE RESTRICT,
  CONSTRAINT fk_cambio_anterior FOREIGN KEY (estado_anterior_id) REFERENCES estado(id) ON DELETE RESTRICT,
  CONSTRAINT fk_cambio_nuevo    FOREIGN KEY (estado_nuevo_id)    REFERENCES estado(id) ON DELETE RESTRICT,
  CONSTRAINT ck_cambio_motivo CHECK (CHAR_LENGTH(TRIM(motivo)) > 0),
  INDEX ix_cambio_ticket (ticket_id, fecha_cambio)
);

CREATE TABLE comentario (
  id        INT AUTO_INCREMENT PRIMARY KEY,
  ticket_id INT NOT NULL,
  texto     VARCHAR(1000) NOT NULL,
  fecha     DATETIME(3) NOT NULL,
  CONSTRAINT fk_comentario_ticket FOREIGN KEY (ticket_id) REFERENCES ticket(id) ON DELETE RESTRICT,
  CONSTRAINT ck_comentario_texto CHECK (CHAR_LENGTH(TRIM(texto)) > 0),
  INDEX ix_comentario_ticket (ticket_id, fecha)
);

-- Datos de catálogo imprescindibles
INSERT INTO prioridad (id, nombre, orden) VALUES (1,'Alta',1),(2,'Media',2),(3,'Baja',3);
INSERT INTO estado (id, nombre, es_inicial, es_cierre, es_reapertura) VALUES
 (1,'Nuevo',1,0,0),(2,'En atención',0,0,1),(3,'En espera',0,0,0),(4,'Cerrado',0,1,0);
