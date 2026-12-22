import { EnumOption } from '../modals/filter/filter-modal.types';

export const DATA_TYPE_CONFIG = {
    dataTypes: [
        { value: 'BlockWithTransactions', label: 'Block with Transactions' },
        { value: 'BlockWithLogs', label: 'Block with Logs' },
        { value: 'BlockWithTraces', label: 'Block with Traces' },
    ] as EnumOption[],

    dataTypeColors: {
        BlockWithTransactions: 'bg-indigo-100 text-indigo-800 dark:bg-indigo-900/30 dark:text-indigo-300',
        BlockWithLogs: 'bg-purple-100 text-purple-800 dark:bg-purple-900/30 dark:text-purple-300',
        BlockWithTraces: 'bg-cyan-100 text-cyan-800 dark:bg-cyan-900/30 dark:text-cyan-300',
    } as { [key: string]: string },

    getDataTypes: (availableDatasets?: string[]): EnumOption[] =>
        (availableDatasets ?? [])
            .filter(value => !!value)
            .map(value => ({
                value,
                label: DATA_TYPE_CONFIG.getDataTypeLabel(value),
            })),

    getAllDataTypes: (): EnumOption[] => DATA_TYPE_CONFIG.dataTypes,

    isSupported: (availableDatasets?: string[]): boolean =>
        !!availableDatasets && availableDatasets.length > 0,

    getDataTypeLabel: (value?: string | null): string => {
        const option = DATA_TYPE_CONFIG.dataTypes.find(o => o.value === value);
        return option?.label || value || 'Unknown';
    },

    getDataTypeColor: (value: string): string => {
        return DATA_TYPE_CONFIG.dataTypeColors[value] || 'bg-gray-100 text-gray-800 dark:bg-gray-900/30 dark:text-gray-300';
    },
};
