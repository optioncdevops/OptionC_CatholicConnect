import type { FieldOption, ImageChoiceOption } from '@app/components/formControls'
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

/** The four cards of the page, in the order of the sacramental register. */
export const SACRAMENT_SECTIONS: readonly SacramentSection[] = Object.freeze([
  { sacramentType: 1, title: 'Baptism Certificate', key: 'Baptism' },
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

/** The templates of one sacrament, in the API's order. */
export const templatesOf = (templates: readonly CertificateTemplate[], sacramentType: CertificateSacrament): CertificateTemplate[] =>
  templates.filter((template) => template.sacramentType === sacramentType)

/** The parish's own templates, by sacrament and in the API's order. */
export const parishTemplatesOf = (templates: readonly CertificateTemplate[]): CertificateTemplate[] => templates.filter((template) => template.isCustom)

/** The title of a sacrament's certificate ("Baptism Certificate"), or '' for an unknown sacrament. */
export const sacramentTitle = (sacramentType: number): string => SACRAMENT_SECTIONS.find((section) => section.sacramentType === sacramentType)?.title ?? ''

/**
 * The preview pictures of the templates that ship with the app (`assets/{Key}-{Code}.jpg`: the sacrament key of SACRAMENT_SECTIONS and the template code,
 * for example `Baptism-Classic.jpg`), each a certificate rendered by the Report API with sample data.
 */
const TEMPLATE_PREVIEWS: Readonly<Record<string, string>> = import.meta.glob<string>('../assets/*.jpg', { eager: true, import: 'default' })

/** The preview picture of a template, or undefined when none ships with the app (a parish template shows the placeholder). */
const templatePreview = (section: SacramentSection, template: CertificateTemplate): string | undefined => TEMPLATE_PREVIEWS[`../assets/${section.key}-${template.code}.jpg`]

/** The picture cards of a sacrament: the template name (the default one says so), its description and its preview picture. */
export const toTemplateOptions = (section: SacramentSection, templates: readonly CertificateTemplate[]): ImageChoiceOption[] =>
  templates.map((template) => ({
    value: intToText(template.id),
    label: template.isDefault ? `${template.name} (Default)` : template.name,
    description: template.description ?? undefined,
    image: templatePreview(section, template),
  }))

/** The id of the template the parish prints, as the chosen card's value; empty when the API marked none. */
export const selectedTemplateId = (templates: readonly CertificateTemplate[]): string => {
  const selected = templates.find((template) => template.isSelected)
  return selected ? intToText(selected.id) : ''
}

/** The sacrament choices of the template dialog. */
export const SACRAMENT_OPTIONS: readonly FieldOption[] = Object.freeze(SACRAMENT_SECTIONS.map((section) => ({ value: intToText(section.sacramentType), label: section.title })))

/** The "Template To Copy" choices of the template dialog for a sacrament: a blank certificate ('') or any template of that sacrament the parish can use. */
export const sourceTemplateOptions = (templates: readonly CertificateTemplate[], sacramentType: string): FieldOption[] => [
  { value: '', label: 'Blank Certificate' },
  ...templates.filter((template) => intToText(template.sacramentType) === sacramentType).map((template) => ({ value: intToText(template.id), label: template.name })),
]

/** The starting values of the template dialog: empty for a new template, the source's sacrament for a copy, the template's own values for an edit. */
export const toTemplateDetailsFormValues = (mode: CertificateTemplateDialogMode): CertificateTemplateDetailsFormValues => {
  if (mode.kind === 'edit') return { sacramentType: intToText(mode.template.sacramentType), sourceTemplateId: '', name: mode.template.name, description: mode.template.description ?? '' }
  if (mode.kind === 'copy') return { sacramentType: intToText(mode.source.sacramentType), sourceTemplateId: intToText(mode.source.id), name: '', description: mode.source.description ?? '' }
  return { sacramentType: '', sourceTemplateId: '', name: '', description: '' }
}

/** The create request of the dialog's values (a blank description is sent as null). */
export const toTemplateCreateInput = (values: CertificateTemplateDetailsFormValues): CertificateTemplateCreateInput => ({
  sacramentType: toPositiveInt(values.sacramentType) ?? 0,
  name: values.name.trim(),
  description: values.description.trim() || null,
  sourceTemplateId: toPositiveInt(values.sourceTemplateId) ?? null,
})

/** The rename request of the dialog's values for a parish template (a blank description is sent as null). */
export const toTemplateUpdateInput = (id: number, values: CertificateTemplateDetailsFormValues): CertificateTemplateUpdateInput => ({
  id,
  name: values.name.trim(),
  description: values.description.trim() || null,
})

/** The report URL the designer opens for a parish template (`BaptismCertificate?template=Custom100001`). */
export const toDesignerReportUrl = (template: CertificateTemplate): string => `${CERTIFICATE_REPORT_NAMES[template.sacramentType]}?${new URLSearchParams({ template: template.code }).toString()}`

/** The template id the designer page received in `location.state` (`{ id }`), or `undefined` when the state is missing or holds no positive id. */
export const designerTemplateIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}
