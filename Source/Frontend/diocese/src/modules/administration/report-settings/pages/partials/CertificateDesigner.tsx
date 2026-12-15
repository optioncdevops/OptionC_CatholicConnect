import DxReportDesigner, { Callbacks, RequestOptions } from 'devexpress-reporting-react/dx-report-designer'
import { fetchSetup } from '@devexpress/analytics-core/analytics-utils'
import { ActionId } from 'devexpress-reporting/designer/actions/actionId'
import 'devextreme/dist/css/dx.light.css'
import '@devexpress/analytics-core/dist/css/dx-analytics.common.css'
import '@devexpress/analytics-core/dist/css/dx-analytics.light.css'
import '@devexpress/analytics-core/dist/css/dx-querybuilder.css'
import 'devexpress-reporting/dist/css/dx-webdocumentviewer.css'
import 'devexpress-reporting/dist/css/dx-reportdesigner.css'
import { reportDesignerAuthorization, reportDesignerHost } from '../../services/reportSettingService'
import type { DesignerMenuEvent, DesignerToolboxEvent } from '../../types/ReportSetting.types'
import { CERTIFICATE_DESIGNER_CONTROLS } from '../../utils/reportSettingUtils'

// The designer sends its own requests (fetch, not httpClient): each one carries the bearer token of the signed-in user, read when it is sent.
fetchSetup.fetchSettings = {
  beforeSend: (settings: RequestInit) => {
    const authorization = reportDesignerAuthorization()
    if (authorization) settings.headers = { ...(settings.headers as Record<string, string> | undefined), Authorization: authorization }
  },
}

/** The menu actions a certificate designer does not offer: a template is created, opened and copied on the Report Settings page, one at a time. */
const HIDDEN_MENU_ACTIONS: readonly string[] = [ActionId.NewReport, ActionId.NewReportViaWizard, ActionId.OpenReport, ActionId.ReportWizard, ActionId.ReportWizardFullScreen, ActionId.SaveAs, ActionId.AddDataSource, ActionId.AddSqlDataSource, ActionId.AddMultiQuerySqlDataSource, ActionId.Scripts, ActionId.Exit]

/** Leaves in the toolbox only the controls a certificate supports (CERTIFICATE_DESIGNER_CONTROLS); the Report API refuses a saved design with any other. */
const customizeToolbox = ({ args }: DesignerToolboxEvent) => {
  Object.entries(args.ControlsFactory.controlsMap).forEach(([type, info]) => {
    if (info && !CERTIFICATE_DESIGNER_CONTROLS.has(type)) info.isToolboxItem = false
  })
}

/** Hides the menu actions of HIDDEN_MENU_ACTIONS and moves Save from the hamburger menu to the toolbar, where it shows as a save icon. */
const customizeMenuActions = ({ args }: DesignerMenuEvent) => {
  HIDDEN_MENU_ACTIONS.forEach((actionId) => {
    const action = args.GetById(actionId)
    if (action) action.visible = false
  })
  const save = args.GetById(ActionId.Save)
  if (save) save.container = 'toolbar'
}

/** The props of the designer: the report URL of the diocese template (`BaptismCertificate?template=Custom100001`), its height and what follows a save. */
export interface CertificateDesignerProps {
  reportUrl: string
  height?: string
  /** Called after the designer saved the layout (the page refreshes the template list). */
  onSaved: () => void
}

/**
 * The DevExpress Web Report Designer (26.1.6, the version of the server packages) of one diocese certificate template, served by the Report API (`DXXRD`, its
 * Preview through `DXXRDV`). The toolbox holds only the certificate controls, the Field List only the certificate's fields, and new, open, Save As, data source and
 * script actions are hidden; the Report API checks the saved design again and shows its own message when it refuses it (F-11). Heavy (DevExtreme), so the page loads
 * this file lazily. The styles are DevExpress's own.
 */
export default function CertificateDesigner({ reportUrl, height = '85vh', onSaved }: CertificateDesignerProps) {
  //#region Render
  return (
    <DxReportDesigner reportUrl={reportUrl} height={height} width="100%">
      <RequestOptions host={reportDesignerHost()} getDesignerModelAction="DXXRD/GetDesignerModel" />
      <Callbacks CustomizeToolbox={customizeToolbox} CustomizeMenuActions={customizeMenuActions} ReportSaved={onSaved} />
    </DxReportDesigner>
  )
  //#endregion
}
