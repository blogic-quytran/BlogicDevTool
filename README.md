# BlogicDevTool

## Host Viewer tab (QA support)

Looks a card transaction up and shows the Merchant DB row next to what the terminal / host hold. Read-only.

1. Log in to the store's SQL server (same login as Backup / Restore DB). The `Merchant DB` list shows the databases
   that have `dbo.TransactionDetail` (Merchant, Merchant_Agent, ...).
2. Search by RefNo, ticket #, invoice #, host transaction ID or order ID, then select a row.
3. `Check terminal / host` (Type `Auto` picks PAX for a numeric serial, Sunmi for a serial with letters):
   - **PAX**: Payment Service `ProcessRequest("PAX", "CHECKSTATUS")` = what the terminal stored (POSLink
     LOCALDETAILREPORT), not a live host query. Needs the store's Payment Service URL (default: the SQL server host,
     `http://<host>/BLogicPaymentService/PaymentService.asmx`; saved per SQL server).
   - **Sunmi**: BlogicConnect `POST http://<terminal ip>:38082/api/transaction/query` = the Sunbay record. The PC must
     reach the terminal on the store LAN.
   - **TSYS host**: not supported. The only Payment Service report action (`USAePayAggregate/GetReport`) writes
     TransactionPending, and `GetReportAndAutoRefund` refunds.
4. Red rows = values differ (amounts by value, sign ignored). Status / Settlement / Date are shown, not compared.

The terminal is busy for a few seconds during a check: do not use it while a payment is running on it.

## Build tab → Own Folder (projects packaged on their own)

A config copies every changed project of its solution into ONE folder (Server → `Server\bin`). A project that ships
on its own - e.g. the Windows service `BLogicMessageHost` with its `Scripts\` - goes in **Own Folder**:

- Format `Project[=Folder][: Extra1, Extra2]`, entries separated by `;`. Example (Server config):
  `BLogicMessageHost: Scripts` → `<Output Base>\BLogicMessageHost\` = exe + exe.config + the whole `Scripts\`.
- The folder is relative to Output Base (default = project name); `Clean first` empties it like the other outputs.
- The project is then left out of the config's normal folder and of `Copy To`. With `Filter by Git Diff` it is
  packaged only when it changed; its extra folders are copied whole (a deploy needs every script), not git-filtered.
- Empty = the old behaviour.

## IIS Manager → Payment Gateway (TSYS Staging / Production)

Switches the local BLogic Payment Service between TSYS **Staging (UAT)** and **Production**. Test PCs only: in-store
PAX refunds on the same PC use `USAePayDomain` too.

- **Switch to STAGING** saves the current values (`payment_gateway.json` next to the DevTool config), starts the
  staging license proxy, then sets `CheckLicenseDomain` = `http://localhost:18081`, `USAePayDomain` =
  `https://stagegw.transnox.com` and `TransITApiUrl` = the stagegw TransIT URL. It also moves
  `TransactionKeyStore.json` aside and recycles the app pool. Web.config is backed up (`Web.config.bak-<time>`).
- **Switch to PRODUCTION** writes the saved values back, stops the proxy and restores the key cache. With nothing
  saved it offers the presets in `payment_gateway.json`.
- **Proxy**: the staging license serves `/store/{id}/secret` without the `/api` the Payment Service adds, so a hidden
  copy of the DevTool exe (`--license-proxy`) forwards it. It survives closing DevTool, not a reboot: run
  `Start proxy` again (the tab shows it in red). Log: `license_proxy.log` (status and size only, never bodies).
- **StoreID** comes from the `Stores` table of the DB that `/BLogicService` points at (type it when not found).
  `Check TSYS credentials` asks both license servers whether the store has TSYS credentials.
