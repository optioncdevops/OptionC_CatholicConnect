import type { FieldOption } from '@app/components/formControls'
import { intToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { CertificateSacrament, CertificateTemplate, CertificateTemplateRouteState, CustomCertificateTemplateFormValues, CustomCertificateTemplateInput, SacramentSection } from '../types/ReportSetting.types'

/** The first tab of the page (Baptism): the one the page opens on. */
export const DEFAULT_SECTION: SacramentSection = Object.freeze({ sacramentType: 1, title: 'Baptism Certificate', key: 'Baptism' })

/** The four tabs of the page, in the order of the sacramental register. */
export const SACRAMENT_SECTIONS: readonly SacramentSection[] = Object.freeze([
  DEFAULT_SECTION,
  { sacramentType: 2, title: 'First Holy Communion Certificate', key: 'HolyCommunion' },
  { sacramentType: 3, title: 'Confirmation Certificate', key: 'Confirmation' },
  { sacramentType: 4, title: 'Holy Matrimony Certificate', key: 'Matrimony' },
])

/** The section of a sacrament (the first one for a value the page does not know). */
export const sectionOf = (sacramentType: CertificateSacrament): SacramentSection =>
  SACRAMENT_SECTIONS.find((section) => section.sacramentType === sacramentType) ?? DEFAULT_SECTION

/** The section of a tab key (the first one for a key the page does not know). */
export const sectionByKey = (key: string): SacramentSection => SACRAMENT_SECTIONS.find((section) => section.key === key) ?? DEFAULT_SECTION

/** The sacraments as the options of the Add Template select. */
export const SACRAMENT_OPTIONS: readonly FieldOption[] = Object.freeze(SACRAMENT_SECTIONS.map((section) => ({ value: intToText(section.sacramentType), label: section.title })))

/** The templates of one sacrament, in the API's order (the catalog layouts first, then the parish's own). */
export const templatesOf = (templates: readonly CertificateTemplate[], sacramentType: CertificateSacrament): CertificateTemplate[] =>
  templates.filter((template) => template.sacramentType === sacramentType)

/** The sacrament the Add Template page was opened with, read from `location.state`. */
export const routeSacramentOf = (state: unknown): CertificateSacrament => {
  const value = (state as CertificateTemplateRouteState | null)?.sacramentType
  return value === 2 || value === 3 || value === 4 ? value : 1
}

/** The empty Add Template form for a sacrament. */
export const emptyCustomTemplate = (sacramentType: CertificateSacrament): CustomCertificateTemplateFormValues => ({
  sacramentType: intToText(sacramentType),
  name: '',
  description: '',
  image: [],
})

/** The multipart input of a valid Add Template form (the schema made sure there is an image; without one the API answers its own 400). */
export const toCustomTemplateInput = (values: CustomCertificateTemplateFormValues): CustomCertificateTemplateInput => ({
  sacramentType: sectionOf((toPositiveInt(values.sacramentType) ?? 1) as CertificateSacrament).sacramentType,
  name: values.name.trim(),
  description: values.description.trim(),
  image: values.image[0],
})
