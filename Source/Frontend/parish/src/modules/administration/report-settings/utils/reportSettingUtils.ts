import type { ImageChoiceOption } from '@app/components/formControls'
import { intToText } from '@app/utilities/valueConvert'
import type { CertificateSacrament, CertificateTemplate, SacramentSection } from '../types/ReportSetting.types'

/** The four cards of the page, in the order of the sacramental register. */
export const SACRAMENT_SECTIONS: readonly SacramentSection[] = Object.freeze([
  { sacramentType: 1, title: 'Baptism Certificate', key: 'Baptism' },
  { sacramentType: 2, title: 'First Holy Communion Certificate', key: 'HolyCommunion' },
  { sacramentType: 3, title: 'Confirmation Certificate', key: 'Confirmation' },
  { sacramentType: 4, title: 'Holy Matrimony Certificate', key: 'Matrimony' },
])

/** The templates of one sacrament, in the API's order. */
export const templatesOf = (templates: readonly CertificateTemplate[], sacramentType: CertificateSacrament): CertificateTemplate[] =>
  templates.filter((template) => template.sacramentType === sacramentType)

/**
 * The preview pictures of the templates that ship with the app (`assets/{Key}-{Code}.jpg`: the sacrament key of SACRAMENT_SECTIONS and the template code,
 * for example `Baptism-Classic.jpg`), each a certificate rendered by the Report API with sample data.
 */
const TEMPLATE_PREVIEWS: Readonly<Record<string, string>> = import.meta.glob<string>('../assets/*.jpg', { eager: true, import: 'default' })

/** The preview picture of a template, or undefined when none ships with the app (a template added later shows the placeholder). */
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
