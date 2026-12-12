-- PostgreSQL, base ESCORIAL. Correr una vez.
BEGIN;

CREATE TABLE web.net_premios (
    id          integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    evento_id   integer NOT NULL REFERENCES web.net_eventos(id),
    descripcion character varying NOT NULL,
    cantidad    integer NOT NULL DEFAULT 1 CHECK (cantidad >= 1),
    activo      boolean NOT NULL DEFAULT true
);
CREATE INDEX ix_net_premios_evento ON web.net_premios(evento_id);

CREATE TABLE web.net_no_participa (
    id        integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    evento_id integer NOT NULL REFERENCES web.net_eventos(id),
    nombre    character varying NOT NULL,
    UNIQUE (evento_id, nombre)
);

ALTER TABLE web.net_sorteos ADD COLUMN premio_id integer NULL REFERENCES web.net_premios(id);
CREATE INDEX ix_net_sorteos_premio ON web.net_sorteos(premio_id);

-- Lista de exclusión (evento 26 = Fiesta Fin de Año 2026). Revisar antes de correr.
INSERT INTO web.net_no_participa (evento_id, nombre)
SELECT 26, n FROM unnest(ARRAY[
 'JUAN PABLO SILVANI','AGUSTIN DONAMARI','RUBEN JORGE CASTRO',
 'SILVIA CRISTINA CARBONELL','JORGE ENRIQUE VITURRO','NOEMI CARMEN CARBONELL',
 'DAMIAN DARIO MOSCATELLI','GABRIEL GUZMAN','ANDRES UBEIRA','CLAUDIO CARANZZI',
 'LUCIO NICOLAS MORONI','JUAN TAURASI','NICOLAS ANIBAL KRECUL','BRUNO FRANCISCO PASSAGLIA'
]) AS n;

GRANT SELECT, INSERT, UPDATE, DELETE ON web.net_premios, web.net_no_participa TO escoaplicf;
GRANT SELECT, INSERT, UPDATE ON web.net_sorteos TO escoaplicf;

COMMIT;
