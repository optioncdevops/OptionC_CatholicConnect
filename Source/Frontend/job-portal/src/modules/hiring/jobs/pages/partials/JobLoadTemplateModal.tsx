import { useState } from 'react'
import { Download, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FormActions, Select } from '@app/components/formControls'
import { Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, Modal } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { useJobFormTemplateOptions, useLoadFormTemplate } from '../../hooks/useJobs'
import type { FormTemplateDetail } from '../../types/Job.types'
import { templatePickerOptions, toTemplatePickerQuery } from '../../utils/jobUtils'
import { toPositiveInt } from '@app/utilities/valueConvert'

export interface JobLoadTemplateModalProps {
  open: boolean
  pageTitle: string
  /** The builder already holds questions: loading replaces them, so it asks first. */
  replaces: boolean
  onClose: () => void
  /** The template was read: fill the builder with it (the dialog has already shown the API's message). */
  onLoad: (template: FormTemplateDetail) => void
}

/** The picker of the dialog: the poster's templates, searched on the server by name. */
function JobLoadTemplateForm({ pageTitle, replaces, onClose, onLoad }: Omit<JobLoadTemplateModalProps, 'open'>) {
  //#region Hooks
  const load = useLoadFormTemplate()
  //#endregion

  //#region States
  const [search, setSearch] = useState('')
  const [chosen, setChosen] = useState('')
  const [confirming, setConfirming] = useState(false)
  const debounced = useDebounce(search, appConfig.searchDebounceMs)
  const templates = useJobFormTemplateOptions(toTemplatePickerQuery(debounced), true)
  //#endregion

  //#region Functions
  const options = templatePickerOptions(templates.data?.items ?? [])
  const noTemplates = !templates.isLoading && !templates.error && debounced === '' && options.length === 0
  //#endregion

  //#region Handlers
  const loadChosen = () => {
    const id = toPositiveInt(chosen)
    if (id === undefined) return
    load.mutate(id, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setConfirming(false)
        if (result.data) onLoad(result.data)
        onClose()
      },
      onError: (e) => { notify.failure(pageTitle, e); setConfirming(false) },
    })
  }

  const askOrLoad = () => {
    if (replaces) setConfirming(true)
    else loadChosen()
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={templates.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(templates.error)}</Alert>
      </Show>
      <Show when={noTemplates} fallback={
        <Select id="ddlFormTemplate" label="Template" required placeholder="Select template" options={options} value={chosen} onChange={(value) => { setChosen(value ?? '') }}
          onSearch={setSearch} loading={templates.isFetching} />
      }>
        <Text id="txtNoFormTemplates" tone="muted">You have no form templates yet. Add one in Form Templates, or use Save As Template.</Text>
      </Show>
      <FormActions variant="inline">
        <Button id="btnConfirmLoadTemplate" variant="primary" startIcon={<Icon as={Download} />} disabled={chosen === ''} loading={load.isPending && !confirming} onClick={askOrLoad}>Load</Button>
        <Button id="btnCancelLoadTemplate" variant="outline" startIcon={<Icon as={X} />} disabled={load.isPending} onClick={onClose}>Cancel</Button>
      </FormActions>
      <ConfirmDialog
        id="dlgReplaceQuestions"
        open={confirming}
        title="Replace Questions"
        message="Are you sure to replace the questions and the résumé and cover-letter settings with this template? Nothing is saved until you save the job."
        confirmLabel="Replace"
        tone="warning"
        loading={load.isPending}
        onConfirm={loadChosen}
        onCancel={() => { setConfirming(false) }}
      />
    </Stack>
  )
  //#endregion
}

/** "Load Template": fills the builder (and the résumé and cover-letter modes) from one of the poster's templates; the questions come without ids. */
export function JobLoadTemplateModal({ open, ...rest }: JobLoadTemplateModalProps) {
  //#region Render
  return (
    <Modal id="dlgLoadFormTemplate" open={open} onClose={rest.onClose} title="Load Template">
      {open ? <JobLoadTemplateForm {...rest} /> : null}
    </Modal>
  )
  //#endregion
}
