import { useState } from 'react'
import { notify } from '@app/components/feedback'
import { Grid, Show, Text } from '@app/components/layout'
import { ConfirmDialog, PrimaryCard } from '@app/components/ui'
import { useDeleteCustomTemplate, useSaveCertificateTemplate } from '../../hooks/useReportSettings'
import type { CertificateTemplate, SacramentSection } from '../../types/ReportSetting.types'
import { CertificateTemplateTile } from './CertificateTemplateTile'

/** The props of one sacrament tab: the page title for the toast, the sacrament, its templates and whether the role may change them. */
export interface CertificateTemplateListProps {
  pageTitle: string
  section: SacramentSection
  templates: CertificateTemplate[]
  canWrite: boolean
}

/**
 * One sacrament tab of Report Settings: every template the parish may print it with (the catalog layouts and its own custom ones) as small tiles. A writer
 * makes a template the one the parish prints with Use (saved at once) and deletes a custom one after a confirmation; a Read Only role sees the tiles only.
 */
export function CertificateTemplateList({ pageTitle, section, templates, canWrite }: CertificateTemplateListProps) {
  //#region Hooks
  const save = useSaveCertificateTemplate()
  const remove = useDeleteCustomTemplate()
  //#endregion

  //#region States
  const [toDelete, setToDelete] = useState<CertificateTemplate | null>(null)
  //#endregion

  //#region Handlers
  const handleUse = (template: CertificateTemplate) => {
    save.mutate({ sacramentType: section.sacramentType, templateId: template.id }, {
      onSuccess: (result) => { notify.result(pageTitle, result) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Render
  return (
    <PrimaryCard id={`card${section.key}Templates`} title={section.title} description="The parish prints this certificate with the selected template.">
      <Show when={templates.length === 0}>
        <Text id={`txtNo${section.key}Templates`} tone="muted">No Templates Yet.</Text>
      </Show>
      <Show when={templates.length > 0}>
        <Grid cols={4}>
          {templates.map((template) => <CertificateTemplateTile key={template.id} template={template} canWrite={canWrite} saving={save.isPending} onUse={handleUse} onDelete={setToDelete} />)}
        </Grid>
      </Show>
      <ConfirmDialog
        id="dlgDeleteTemplate"
        open={toDelete !== null}
        title="Delete Template"
        message={toDelete ? `${toDelete.name} Will Be Deleted. A Certificate Printed With It Falls Back To The Default Template.` : ''}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </PrimaryCard>
  )
  //#endregion
}
