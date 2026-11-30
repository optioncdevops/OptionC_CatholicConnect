import { zodResolver } from '@hookform/resolvers/zod'
import { useMemo } from 'react'
import { FileText, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FormSelect } from '@app/components/formControls'
import { Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useConvertEventToNews, useEventNewsOptions } from '../hooks/useEvents'
import type { EventConvertToNewsFormValues } from '../types/Event.types'
import { convertedNewsIdFromError, lookupOptions, toConvertToNewsInput } from '../utils/eventUtils'
import { eventConvertToNewsSchema } from '../validators/Event.validator'

/** The event Convert To News is asked for. */
export interface ConvertToNewsTarget {
  id: number
  title: string
}

export interface ConvertToNewsModalProps {
  /** The finished, published event to convert; null keeps the dialog closed. */
  target: ConvertToNewsTarget | null
  pageTitle: string
  onClose: () => void
}

/**
 * Convert To News of one finished, published event (the Past list's row action and the view page): the person chooses the news category, the API creates a draft
 * news item from the event (title, descriptions, date, audience, banner, gallery and flyer copied; the event is not changed) and the page opens it in Edit News for
 * review. An event already converted answers 409 with the news item made earlier, which is opened instead. The outcome is the API's message.
 */
export function ConvertToNewsModal({ target, pageTitle, onClose }: ConvertToNewsModalProps) {
  //#region Hooks
  const navigate = useNavigate()
  const options = useEventNewsOptions(target !== null)
  const convert = useConvertEventToNews()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset } = useForm<EventConvertToNewsFormValues>({ resolver: zodResolver(eventConvertToNewsSchema), defaultValues: { categoryId: '' } })
  //#endregion

  //#region Functions
  const categories = useMemo(() => lookupOptions(options.data?.categories ?? []), [options.data])
  //#endregion

  //#region Handlers
  const close = () => {
    reset()
    onClose()
  }

  const openNews = (newsId: number) => {
    close()
    void navigate('/edit-news', { state: { id: newsId } })
  }

  const onValid = (values: EventConvertToNewsFormValues) => {
    if (!target) return
    convert.mutate(toConvertToNewsInput(target.id, values), {
      onSuccess: (result) => { notify.result(pageTitle, result); openNews(result.data) },
      onError: (e) => {
        notify.failure(pageTitle, e)
        const existing = convertedNewsIdFromError(e)
        if (existing !== undefined) openNews(existing)
      },
    })
  }

  const onInvalid = (errors: FieldErrors<EventConvertToNewsFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgConvertEventToNews"
      open={target !== null}
      onClose={close}
      title="Convert To News"
      description="A draft news item is made from this event; the event itself is not changed."
      footer={(
        <>
          <Button id="btnConfirmConvertEventToNews" startIcon={<Icon as={FileText} />} loading={convert.isPending} onClick={() => { void submit() }}>Convert</Button>
          <Button id="btnCancelConvertEventToNews" variant="outline" startIcon={<Icon as={X} />} onClick={close}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <Show when={options.error}>
          <Alert tone="danger" title={pageTitle}>{errorMessage(options.error)}</Alert>
        </Show>
        <Text id="txtConvertEventTitle" weight="semibold">{target?.title}</Text>
        <FormSelect id="ddlConvertNewsCategory" control={control} name="categoryId" label="News Category" required options={categories} placeholder="Select news category" />
      </Stack>
    </Modal>
  )
  //#endregion
}
