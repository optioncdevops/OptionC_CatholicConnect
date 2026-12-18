import { PortalCard } from '@app/components/portal'
import { useState } from 'react'
import { BookOpen, Save, Trash2 } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormTextarea } from '@app/components/formControls'
import { Grid, Row, ScrollArea, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, EmptyState, IconButton, Icon, Skeleton, TertiaryCard } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { intToText } from '@app/utilities/valueConvert'
import { useDeleteJournalEntry, useJournalEntries, useSaveJournalEntry } from '../../hooks/useToday'
import type { JournalEntry, JournalFormValues } from '../../types/Today.types'
import { JOURNAL_PAGE_MAX, JOURNAL_PAGE_STEP, TODAY_TEXT, emptyJournalFormValues, shortEntryDate, toJournalInput, toJournalQuery } from '../../utils/todayUtils'
import { TODAY_FIELD_LIMITS, journalEntrySchema } from '../../validators/Today.validator'

interface JournalCardProps {
  pageTitle: string
  canWrite: boolean
}

/** The My Prayer Journal card: the entry form (needs write access), the server-paged list with Show More, and the delete confirmation. */
export function JournalCard({ pageTitle, canWrite }: JournalCardProps) {
  //#region Hooks
  const save = useSaveJournalEntry()
  const remove = useDeleteJournalEntry()
  //#endregion

  //#region States
  const [pageSize, setPageSize] = useState(JOURNAL_PAGE_STEP)
  const [formError, setFormError] = useState<string>()
  const [toDelete, setToDelete] = useState<JournalEntry | null>(null)
  const entries = useJournalEntries(toJournalQuery(pageSize))
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting } } = useForm<JournalFormValues>({ resolver: zodResolver(journalEntrySchema), defaultValues: emptyJournalFormValues() })
  //#endregion

  //#region Handlers
  const handleValid = async (v: JournalFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toJournalInput(v)))
      reset(emptyJournalFormValues())
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<JournalFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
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
  const items = entries.data?.items ?? []
  const total = entries.data?.totalCount ?? 0
  return (
    <PortalCard id="cardPrayerJournal" icon={<Icon as={BookOpen} size="md" />} title="My Prayer Journal" description={TODAY_TEXT.journalSubtitle}>
      <Grid cols={canWrite ? 2 : 1} gap={4} align="stretch">
        <Show when={canWrite}>
          <Form id="formPrayerJournal" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} submitting={isSubmitting}>
            <FormTextarea control={control} id="txtaJournalEntry" name="entry" label="Journal Entry" rows={3} placeholder="Private - only you can see this." maxLength={TODAY_FIELD_LIMITS.entry} showCount required />
            <FormActions>
              <Button startIcon={<Icon as={Save} />} id="btnSaveJournalEntry" type="submit" variant="primary" loading={isSubmitting}>Save Entry</Button>
            </FormActions>
          </Form>
        </Show>
        <Stack gap={3}>
        <Show when={entries.error}>
          <Alert tone="danger" title={pageTitle}>{errorMessage(entries.error)}</Alert>
        </Show>
        <Show when={entries.isLoading}>
          <Skeleton height="lg" />
        </Show>
        <Show when={!entries.isLoading && !entries.error && items.length === 0}>
          <EmptyState title="No Entries Yet" description={TODAY_TEXT.noJournalEntries} icon={<Icon as={BookOpen} />} />
        </Show>
        <ScrollArea id="areaJournalEntries" label="Journal Entries" height={canWrite ? 'fill' : 'sm'}>
        <Stack gap={3}>
        {items.map((item) => (
          <TertiaryCard key={item.id} id={`cardJournalEntry${intToText(item.id)}`}>
            <Row justify="between" align="start" gap={2}>
              <Stack gap={1}>
                <Text size="xs" tone="muted" weight="semibold">{shortEntryDate(item.entryDate)}</Text>
                <Text>{item.entry}</Text>
              </Stack>
              <Show when={canWrite}>
                <IconButton id={`ibtnDeleteJournalEntry${intToText(item.id)}`} label="Delete Entry" icon={<Icon as={Trash2} />} size="sm" onClick={() => { setToDelete(item) }} />
              </Show>
            </Row>
          </TertiaryCard>
        ))}
        </Stack>
        </ScrollArea>
        <Show when={items.length < total && pageSize < JOURNAL_PAGE_MAX}>
          <Row justify="center">
            <Button id="btnShowMoreJournal" variant="outline" loading={entries.isFetching} onClick={() => { setPageSize((current) => current + JOURNAL_PAGE_STEP) }}>Show More</Button>
          </Row>
        </Show>
        </Stack>
      </Grid>
      <ConfirmDialog
        id="dlgDeleteJournalEntry"
        open={toDelete !== null}
        title="Delete Entry"
        message="Are you sure to delete this journal entry?"
        recordName={toDelete ? shortEntryDate(toDelete.entryDate) : undefined}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </PortalCard>
  )
  //#endregion
}
