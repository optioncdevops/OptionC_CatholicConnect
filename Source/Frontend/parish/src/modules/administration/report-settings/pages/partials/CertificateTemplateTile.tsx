import { CheckCircle2, Copy, Palette, Pencil, Trash2 } from '@app/components/icons/fontAwesome'
import { Row, Show } from '@app/components/layout'
import { Badge, Button, Icon, IconButton, ImagePreview, SecondaryCard } from '@app/components/ui'
import type { CertificateTemplate, CertificateTemplateDialogMode } from '../../types/ReportSetting.types'
import { templatePreview } from '../../utils/reportSettingUtils'

/** The props of one template tile: the template, whether the role may change it, whether a choice is being saved, and the tile's actions. */
export interface CertificateTemplateTileProps {
  template: CertificateTemplate
  canWrite: boolean
  saving: boolean
  onUse: (template: CertificateTemplate) => void
  onOpenDialog: (mode: CertificateTemplateDialogMode) => void
  onDesign: (template: CertificateTemplate) => void
  onDelete: (template: CertificateTemplate) => void
}

/**
 * One template of a sacrament tab: a small preview (the picture that ships with a built-in layout, a placeholder for a parish template), its name, its badges
 * (Selected, Default, Parish) and, for a writer, Use and Copy on every template and Design, Edit and Delete on a parish template.
 */
export function CertificateTemplateTile({ template, canWrite, saving, onUse, onOpenDialog, onDesign, onDelete }: CertificateTemplateTileProps) {
  //#region Render
  const key = String(template.id)
  return (
    <SecondaryCard
      id={`cardTemplate${key}`}
      title={template.name}
      actions={canWrite ? (
        <Row gap={1}>
          <Show when={template.isCustom}>
            <IconButton id={`btnDesignTemplate${key}`} label={`Design ${template.name}`} size="sm" icon={<Icon as={Palette} />} onClick={() => { onDesign(template) }} />
            <IconButton id={`btnEditTemplate${key}`} label={`Edit ${template.name}`} size="sm" icon={<Icon as={Pencil} />} onClick={() => { onOpenDialog({ kind: 'edit', template }) }} />
          </Show>
          <IconButton id={`btnCopyTemplate${key}`} label={`Copy ${template.name}`} size="sm" icon={<Icon as={Copy} />} onClick={() => { onOpenDialog({ kind: 'copy', source: template }) }} />
          <Show when={template.isCustom}>
            <IconButton id={`btnDeleteTemplate${key}`} label={`Delete ${template.name}`} tone="danger" size="sm" icon={<Icon as={Trash2} />} onClick={() => { onDelete(template) }} />
          </Show>
        </Row>
      ) : undefined}
      footer={
        <Row gap={2} justify="between">
          <Row gap={2} wrap>
            <Show when={template.isSelected}><Badge tone="success" dot>Selected</Badge></Show>
            <Show when={template.isDefault}><Badge tone="info">Default</Badge></Show>
            <Show when={template.isCustom}><Badge tone="gold">Parish</Badge></Show>
          </Row>
          <Show when={canWrite && !template.isSelected}>
            <Button id={`btnUseTemplate${key}`} size="sm" variant="outline" startIcon={<Icon as={CheckCircle2} />} disabled={saving} onClick={() => { onUse(template) }}>Use</Button>
          </Show>
        </Row>
      }
    >
      <ImagePreview id={`imgTemplate${key}`} src={templatePreview(template)} alt={template.name} caption={template.description ?? template.code} fit="contain" />
    </SecondaryCard>
  )
  //#endregion
}
