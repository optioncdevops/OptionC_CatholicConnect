import { Stack, Text } from '@app/components/layout'

/** The API's message for each rule a pending row fails, one per line. */
export function ImportErrorList({ errors }: { errors: string[] }) {
  return (
    <Stack gap={1}>
      {errors.map((message) => <Text key={message} tone="danger">{message}</Text>)}
    </Stack>
  )
}
