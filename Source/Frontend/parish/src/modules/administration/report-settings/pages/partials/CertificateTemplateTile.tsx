import { CheckCircle2, Trash2 } from '@app/components/icons/fontAwesome'
import { Row, Show, Text } from '@app/components/layout'
import { Badge, Button, Icon, IconButton, ImagePreview, SecondaryCard } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useCertificateTemplateImage } from '../../hooks/useReportSettings'
import type { CertificateTemplate } from '../../types/ReportSetting.types'

/** The props of one template tile: the template, whether the role may change, whether a choice is being saved, and the two actions. */
export interface CertificateTemplateTileProps {
  template: CertificateTemplate
  canWrite: boolean
  saving: boolean
  onUse: (template: CertificateTemplate) => void
  onDelete: (template: CertificateTemplate) => void
}

/**
 * One template of a sacrament tab: a small preview (the image from the API, a placeholder for a catalog layout without one), its name, its badges
 * (Selected, Default, Custom), its description and, for a writer, Use This Template and, on a custom template, Delete.
 */
export function CertificateTemplateTile({ template, canWrite, saving, onUse, onDelete }: CertificateTemplateTileProps) {
  //#region Hooks
  const image = useCertificateTemplateImage(template.id, template.hasImage)
  const url = useObjectUrl(image.data)
  //#endregion

  //#region Render
  const key = String(template.id)
  return (
    <SecondaryCard
      id={`cardTemplate${key}`}
      title={template.name}
      actions={canWrite && template.isCustom ? <IconButton id={`btnDeleteTemplate${key}`} label={`Delete ${template.name}`} tone="danger" size="sm" icon={<Icon as={Trash2} />} onClick={() => { onDelete(template) }} /> : undefined}
      footer={
        <Row gap={2} justify="between">
          <Row gap={2} wrap>
            <Show when={template.isSelected}><Badge tone="success" dot>Selected</Badge></Show>
            <Show when={template.isDefault}><Badge tone="info">Default</Badge></Show>
            <Show when={template.isCustom}><Badge tone="gold">Custom</Badge></Show>
          </Row>
          <Show when={canWrite && !template.isSelected}>
            <Button id={`btnUseTemplate${key}`} size="sm" variant="outline" startIcon={<Icon as={CheckCircle2} />} disabled={saving} onClick={() => { onUse(template) }}>Use</Button>
          </Show>
        </Row>
      }
    >
      <ImagePreview id={`imgTemplate${key}`} src={url} alt={template.name} caption={template.description ?? template.code} loading={template.hasImage && image.isLoading} fit="contain" />
      <Show when={template.hasImage && image.isError}>
        <Text tone="muted">Image Not Available.</Text>
      </Show>
    </SecondaryCard>
  )
  //#endregion
}
