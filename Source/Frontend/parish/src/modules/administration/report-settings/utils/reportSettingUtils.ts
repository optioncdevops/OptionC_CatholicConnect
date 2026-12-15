import type { FieldOption } from '@app/components/formControls'
import { intToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  CertificateSacrament,
  CertificateTemplate,
  CertificateTemplateCreateInput,
  CertificateTemplateDetailsFormValues,
  CertificateTemplateDialogMode,
  CertificateTemplateUpdateInput,
  SacramentSection,
} from '../types/ReportSetting.types'

/** The first tab of the page (Baptism): the one the page opens on. */
export const DEFAULT_SECTION: SacramentSection = Object.freeze({ sacramentType: 1, title: 'Baptism Certificate', key: 'Baptism' })

/** The four tabs of the page, in the order of the sacramental register. */
export const SACRAMENT_SECTIONS: readonly SacramentSection[] = Object.freeze([
  DEFAULT_SECTION,
  { sacramentType: 2, title: 'First Holy Communion Certificate', key: 'HolyCommunion' },
  { sacramentType: 3, title: 'Confirmation Certificate', key: 'Confirmation' },
  { sacramentType: 4, title: 'Holy Matrimony Certificate', key: 'Matrimony' },
])

/** The routes of the module: the page and the certificate designer of one parish template (its id travels in `location.state`, F-22). */
export const REPORT_SETTING_ROUTES = Object.freeze({
  page: '/report-settings',
  designer: '/report-settings-designer',
} as const)

/** The Report API report of each sacrament's certificate (Report API `PrintCatalog`): the designer opens `{report}?template={code}`. */
const CERTIFICATE_REPORT_NAMES: Readonly<Record<CertificateSacrament, string>> = Object.freeze({
  1: 'BaptismCertificate',
  2: 'HolyCommunionCertificate',
  3: 'ConfirmationCertificate',
  4: 'MatrimonyCertificate',
})

/**
 * The controls the certificate designer's toolbox offers (DevExpress control types; Report API `CertificateDesignRules.AllowedControlTypes`, which is authoritative
 * and refuses a saved design with any other control): text, check box, page info, bar code, picture, line, shape, panel and table.
 */
export const CERTIFICATE_DESIGNER_CONTROLS: ReadonlySet<string> = new Set(['XRLabel', 'XRCheckBox', 'XRPageInfo', 'XRBarCode', 'XRPictureBox', 'XRLine', 'XRShape', 'XRPanel', 'XRTable', 'XRTableRow', 'XRTableCell'])

/** The templates of one sacrament: the one the parish prints first, then the others in the API's order. */
export const templatesOf = (templates: readonly CertificateTemplate[], sacramentType: CertificateSacrament): CertificateTemplate[] => {
  const ofSacrament = templates.filter((template) => template.sacramentType === sacramentType)
  return [...ofSacrament.filter((template) => template.isSelected), ...ofSacrament.filter((template) => !template.isSelected)]
}

/** The section of a tab key (the first one for a key the page does not know). */
export const sectionByKey = (key: string): SacramentSection => SACRAMENT_SECTIONS.find((section) => section.key === key) ?? DEFAULT_SECTION

/** The title of a sacrament's certificate ("Baptism Certificate"), or '' for an unknown sacrament. */
export const sacramentTitle = (sacramentType: number): string => SACRAMENT_SECTIONS.find((section) => section.sacramentType === sacramentType)?.title ?? ''

/**
 * The preview pictures of the templates that ship with the app (`assets/{Key}-{Code}.jpg`: the sacrament key of SACRAMENT_SECTIONS and the template code,
 * for example `Baptism-Classic.jpg`), each a certificate rendered by the Report API with sample data.
 */
const TEMPLATE_PREVIEWS: Readonly<Record<string, string>> = import.meta.glob<string>('../assets/*.jpg', { eager: true, import: 'default' })

/**
 * The preview picture of a template tile: the one that ships with a built-in layout, or for a parish or diocese template the one of the built-in layout it
 * started from (`baseCode`, so a copy keeps its picture); undefined when there is none (a template started blank shows the placeholder).
 */
export const templatePreview = (template: CertificateTemplate): string | undefined => {
  const prefix = `../assets/${SACRAMENT_SECTIONS.find((section) => section.sacramentType === template.sacramentType)?.key ?? ''}-`
  return TEMPLATE_PREVIEWS[`${prefix}${template.code}.jpg`] ?? (template.baseCode ? TEMPLATE_PREVIEWS[`${prefix}${template.baseCode}.jpg`] : undefined)
}

/** Whether a template's tile shows its own banner (a parish or diocese template with one) rather than the shipped picture. */
export const showsBanner = (template: CertificateTemplate): boolean => (template.isCustom || template.isDiocese) && template.hasBanner

/** The sacrament choices of the template dialog. */
export const SACRAMENT_OPTIONS: readonly FieldOption[] = Object.freeze(SACRAMENT_SECTIONS.map((section) => ({ value: intToText(section.sacramentType), label: section.title })))

/** The "Template To Copy" choices of the template dialog for a sacrament: a blank certificate ('') or any template of that sacrament the parish can use (a diocese one marked). */
export const sourceTemplateOptions = (templates: readonly CertificateTemplate[], sacramentType: string): FieldOption[] => [
  { value: '', label: 'Blank Certificate' },
  ...templates.filter((template) => intToText(template.sacramentType) === sacramentType).map((template) => ({ value: intToText(template.id), label: template.isDiocese ? `${template.name} (Diocese)` : template.name })),
]

/** The starting values of the template dialog: empty for a new template, the source's sacrament for a copy, the template's own values for an edit. */
export const toTemplateDetailsFormValues = (mode: CertificateTemplateDialogMode): CertificateTemplateDetailsFormValues => {
  if (mode.kind === 'edit') return { sacramentType: intToText(mode.template.sacramentType), sourceTemplateId: '', name: mode.template.name, description: mode.template.description ?? '', banner: [], removeBanner: false }
  if (mode.kind === 'copy') return { sacramentType: intToText(mode.source.sacramentType), sourceTemplateId: intToText(mode.source.id), name: '', description: mode.source.description ?? '', banner: [], removeBanner: false }
  return { sacramentType: '', sourceTemplateId: '', name: '', description: '', banner: [], removeBanner: false }
}

/** The create request of the dialog's values (a blank description is sent as null; no banner chosen keeps the source's on a copy). */
export const toTemplateCreateInput = (values: CertificateTemplateDetailsFormValues): CertificateTemplateCreateInput => ({
  sacramentType: toPositiveInt(values.sacramentType) ?? 0,
  name: values.name.trim(),
  description: values.description.trim() || null,
  sourceTemplateId: toPositiveInt(values.sourceTemplateId) ?? null,
  banner: values.banner[0] ?? null,
})

/** The edit request of the dialog's values for a parish template (a blank description is sent as null; a new banner wins over Remove Banner). */
export const toTemplateUpdateInput = (id: number, values: CertificateTemplateDetailsFormValues): CertificateTemplateUpdateInput => ({
  id,
  name: values.name.trim(),
  description: values.description.trim() || null,
  banner: values.banner[0] ?? null,
  removeBanner: values.banner.length === 0 && values.removeBanner,
})

/** The template a dialog shows the current picture of: the edited template, the template to copy, or the one chosen under "Template To Copy". */
export const dialogPictureTemplate = (mode: CertificateTemplateDialogMode, templates: readonly CertificateTemplate[], sourceTemplateId: string): CertificateTemplate | undefined => {
  if (mode.kind === 'edit') return mode.template
  if (mode.kind === 'copy') return mode.source
  return templates.find((template) => intToText(template.id) === sourceTemplateId)
}

/** The report URL the designer opens for a parish template (`BaptismCertificate?template=Custom100001`). */
export const toDesignerReportUrl = (template: CertificateTemplate): string => `${CERTIFICATE_REPORT_NAMES[template.sacramentType]}?${new URLSearchParams({ template: template.code }).toString()}`

/** The template id the designer page received in `location.state` (`{ id }`), or `undefined` when the state is missing or holds no positive id. */
export const designerTemplateIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}
