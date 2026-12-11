# 📈 Motor Financiero, Amortizaciones y Cobranzas

> **PrestaPro Financial Engine Core Specification**  
> Documento que detalla las fórmulas matemáticas, sistemas de amortización, cascada de imputación contable, cálculo de punitorios de mora, liquidación anticipada (*Payoff*), refinanciaciones y arqueo de caja.

---

## 1. Sistemas de Amortización Soportados

PrestaPro implementa 4 sistemas de amortización estándar con soporte multi-frecuencia (**Diario, Semanal, Quincenal y Mensual**):

### 🇫🇷 A. Sistema Francés (Cuota Fija / Interés Decreciente)
- **Fórmula de la Cuota:**
  $$C = P \cdot \frac{i \cdot (1 + i)^n}{(1 + i)^n - 1}$$
  *Donde $P$ = Capital Otorgado, $i$ = Tasa periódica, $n$ = Cantidad de cuotas.*
- **Comportamiento:** La cuota total se mantiene constante. El componente de interés disminuye con el tiempo y la amortización de capital aumenta progresivamente.

### 🇩🇪 B. Sistema Alemán (Amortización de Capital Constante)
- **Amortización Periódica de Capital:**
  $$A = \frac{P}{n}$$
- **Interés Periódico:**
  $$I_k = \text{Saldo Deudor}_{k-1} \cdot i$$
- **Cuota Total:** $C_k = A + I_k$ (la cuota decrece período tras período).

### 🇺🇸 C. Sistema Americano (Interés Periódico + Capital al Vencimiento)
- **Cuotas 1 a $n-1$:** $C = P \cdot i$ (solo intereses).
- **Cuota Final $n$:** $C_n = P + (P \cdot i)$ (devolución íntegra del capital + interés final).

### ⚡ D. Tasa Fija Directa (Flat Rate / Crédito Rápido / Diario)
- **Interés Total:** $I_{\text{total}} = P \cdot i \cdot n$
- **Cuota Fija:** $C = \frac{P + I_{\text{total}}}{n}$
- Ideal para préstamos comerciales diarios o semanales de microfinanzas y comercio minorista.

---

## 2. Cascada de Imputación Contable en Pagos

Al ingresar un pago (individual o en cascada), PrestaPro sigue rigurosamente el principio contable financiero:

```
[Monto Abonado por el Cliente]
        │
        ▼
1. Punitorios por Mora Devengados ──> (Se cancela primero el recargo por mora)
        │
        ▼
2. Interés Compensatorio Pendiente ──> (Se cancela el interés de la cuota)
        │
        ▼
3. Amortización de Capital Puro  ──> (Reduce el saldo deudor del préstamo)
```

---

## 3. Fórmulas de Punitorios de Mora

- **Días de Atraso Efectivos:**
  $$\text{Días Mora} = \max(0, (\text{Fecha Cobro} - \text{Fecha Vencimiento}) - \text{Días de Gracia})$$
- **Recargo Moratorio:**
  $$\text{Monto Mora} = \text{Monto Cuota} \cdot \left(\frac{\text{Tasa Mora Diaria}}{100}\right) \cdot \text{Días Mora}$$
- **Mora Pendiente:** punitorios devengados menos los ya cobrados en pagos aprobados de la misma cuota; un pago parcial nunca vuelve a cobrar la mora ya abonada. Con una tasa de mora configurada en 0% no se generan punitorios.

---

## 4. Cancelación Anticipada (*Payoff* / Libre Deuda)

Cuando un prestatario decide cancelar su préstamo antes de término:
1. Se calcula el **Capital Pendiente no amortizado** de las cuotas futuras.
2. Se **descuentan al 100% los intereses futuros no devengados** (bonificación total).
3. Se adiciona únicamente la mora devengada a la fecha de liquidación.
   - Las cuotas ya vencidas se cancelan por su saldo completo (capital + interés devengado); sólo se bonifica el interés de las cuotas futuras.
   - El monto abonado más el descuento informado debe cubrir el total de la liquidación; el cobro queda desglosado en mora, interés y capital.
4. Se registra automáticamente el ingreso contable en caja y se genera el recibo con sello de Libre Deuda.

---

## 5. Refinanciación y Consolidación de Deuda

Cuando un cliente acumula mora y requiere un nuevo plan de facilidades:
1. El motor calcula la deuda consolidada: $\text{Capital Pendiente} + \text{Intereses Vencidos} + \text{Mora Acumulada}$.
2. Permite aplicar una **Quita de Punitorios** acordada con el cliente.
3. El préstamo anterior se marca como `Refinanciado` (Estado 5) y se emite un nuevo préstamo por el capital neto acordado con nuevo cronograma y pagaré.

---

## 6. Estado de Cuenta Consolidado del Cliente

El sistema genera en 1 solo clic el extracto histórico completo en **PDF y CSV** (`/api/export/account-statement/{dni}`):
- Resumen de créditos activos y cancelados.
- Cronograma histórico de cuotas y saldos pendientes.
- Historial detallado de cobranzas con número de recibo y hash criptográfico.
- Balance consolidado de capital colocado vs recuperado.

---

## 7. Tesorería, Arqueo y Control de Bóveda

```
                  ┌─────────────────────────────────┐
                  │    BÓVEDA / CAJA FUERTE CENTRAL │
                  └────────────────┬────────────────┘
                                   │
              Transferencia /      │ Rendición Diaria de
              Fondo Inicial        │ Cobranzas (Acta + Firma)
                                   ▼
                  ┌─────────────────────────────────┐
                  │   CAJAS AUXILIARES / COBRADORES │
                  └─────────────────────────────────┘
                                   │
                                   ▼
                      Cobro a Clientes en Calle /
                      Comprobante Térmico ESC/POS
```

- **Arqueo de Caja Diario:**
  $$\text{Diferencia} = \text{Saldo Físico Contado} - \text{Saldo Teórico del Sistema}$$
  - $\text{Diferencia} = 0$: Caja cuadrada perfectamente.
  - $\text{Diferencia} < 0$: Faltante de caja (requiere justificación en observaciones).
  - $\text{Diferencia} > 0$: Sobrante de caja.
