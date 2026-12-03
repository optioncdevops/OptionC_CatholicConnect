import { CheckCircle2, Copy, ImagePlus, MoreHorizontal, Palette, Pencil, Trash2 } from '@app/components/icons/fontAwesome'
import { Row, Show } from '@app/components/layout'
import { Badge, Button, Icon, IconButton, ImagePreview, MenuDropdown, SecondaryCard, type MenuItemDef } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useCertificateTemplateBanner } from '../../hooks/useReportSettings'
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
  /** Opens the banner dialog of a parish template. */
  onBanner: (template: CertificateTemplate) => void
}

/**
 * One template of a sacrament tab, small enough for six in a row: a preview (the picture that ships with a built-in layout, the banner a parish uploaded for
 * its own template, else a placeholder), its name, its badges (Selected, Default, Parish) and, for a writer, Use on the tile and one action menu: Copy on
 * every template, and Design, Edit, Upload Banner and Delete on a parish template. The template the parish prints is highlighted.
 */
export function CertificateTemplateTile({ template, canWrite, saving, onUse, onOpenDialog, onDesign, onDelete, onBanner }: CertificateTemplateTileProps) {
  //#region Hooks
  const banner = useCertificateTemplateBanner(template)
  const bannerUrl = useObjectUrl(banner.data)
  //#endregion

  //#region Functions
  const key = String(template.id)
  const parishItems: MenuItemDef[] = template.isCustom
    ? [
        { key: 'design', id: `menuItemDesignTemplate${key}`, label: 'Design', icon: <Icon as={Palette} />, onSelect: () => { onDesign(template) } },
        { key: 'edit', id: `menuItemEditTemplate${key}`, label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { onOpenDialog({ kind: 'edit', template }) } },
        { key: 'banner', id: `menuItemBannerTemplate${key}`, label: 'Upload Banner', icon: <Icon as={ImagePlus} />, onSelect: () => { onBanner(template) } },
      ]
    : []
  const items: MenuItemDef[] = [
    ...parishItems,
    { key: 'copy', id: `menuItemCopyTemplate${key}`, label: 'Copy', icon: <Icon as={Copy} />, onSelect: () => { onOpenDialog({ kind: 'copy', source: template }) } },
    ...(template.isCustom ? [{ key: 'delete', id: `menuItemDeleteTemplate${key}`, label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { onDelete(template) } }] : []),
  ]
  //#endregion

  //#region Render
  return (
    <SecondaryCard
      id={`cardTemplate${key}`}
      title={template.name}
      highlighted={template.isSelected}
      actions={canWrite ? (
        <MenuDropdown
          id={`menuTemplate${key}`}
          items={items}
          render={(props) => <IconButton id={`ibtnTemplateActions${key}`} label={`${template.name} Actions`} size="sm" icon={<Icon as={MoreHorizontal} />} {...props} />}
        />
      ) : undefined}
      footer={
        <Row gap={2} justify="between" wrap>
          <Row gap={1} wrap>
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
      <ImagePreview id={`imgTemplate${key}`} src={template.isCustom ? bannerUrl : templatePreview(template)} alt={template.name} caption={template.description ?? template.code} fit="contain" loading={banner.isLoading} />
    </SecondaryCard>
  )
  //#endregion
}
