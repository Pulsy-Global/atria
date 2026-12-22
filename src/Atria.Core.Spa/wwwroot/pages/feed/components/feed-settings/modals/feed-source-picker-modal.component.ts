import { CommonModule } from '@angular/common';
import { Component, Inject, ViewEncapsulation } from '@angular/core';
import { FormGroup, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import {
    MAT_DIALOG_DATA,
    MatDialogModule,
    MatDialogRef,
} from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatSelectModule } from '@angular/material/select';
import { MatTooltipModule } from '@angular/material/tooltip';
import { EnumOption } from 'shared/modals/filter/filter-modal.types';
import { Environment, Network } from '../../../../../api/api.client';
import { DATA_TYPE_CONFIG } from '../../../../../shared/config/data-type.config';
import { STRING_EMPTY } from '../../../../../shared/core/constants/common.constants';

export interface FeedSourcePickerModalData {
    feedForm: FormGroup;
    networks: Network[];
    environments: Environment[];
    dataTypeOptions: EnumOption[];
    onNetworkChange?: (value: string) => void;
}

@Component({
    selector: 'feed-source-picker-modal',
    standalone: true,
    templateUrl: './feed-source-picker-modal.component.html',
    styleUrls: ['./feed-source-picker-modal.component.scss'],
    encapsulation: ViewEncapsulation.None,
    imports: [
        CommonModule,
        ReactiveFormsModule,
        MatDialogModule,
        MatButtonModule,
        MatFormFieldModule,
        MatSelectModule,
        MatIconModule,
        MatTooltipModule,
    ],
})
export class FeedSourcePickerModalComponent {
    constructor(
        public dialogRef: MatDialogRef<FeedSourcePickerModalComponent>,
        @Inject(MAT_DIALOG_DATA) public data: FeedSourcePickerModalData
    ) {}

    onClose(): void {
        this.dialogRef.close();
    }

    isNetworkSupported(network: Network): boolean {
        return (network.environments ?? []).some((environment) =>
            this.isEnvironmentSupported(environment)
        );
    }

    isEnvironmentSupported(environment: Environment): boolean {
        return DATA_TYPE_CONFIG.isSupported(environment.availableDatasets);
    }

    hasDatasets(): boolean {
        return this.data.dataTypeOptions.length > 0;
    }

    onNetworkChange(value: string): void {
        const selectedNetwork = this.data.networks.find(
            (n) => n.title === value
        );
        this.data.environments = selectedNetwork?.environments || [];
        this.data.onNetworkChange?.(value);

        const environment =
            this.data.environments.find((item) =>
                this.isEnvironmentSupported(item)
            ) ?? null;

        if (environment) {
            this.data.feedForm.patchValue({ environment: environment.id });
            this.updateDataTypeOptions(environment);
        } else {
            this.data.feedForm.patchValue({
                environment: STRING_EMPTY,
                dataset: null,
            });
            this.data.dataTypeOptions = [];
        }
    }

    onEnvironmentChange(environmentId: string): void {
        const selectedEnvironment = this.data.environments.find(
            (e) => e.id === environmentId
        );
        if (selectedEnvironment) {
            this.updateDataTypeOptions(selectedEnvironment);
        }
    }

    private updateDataTypeOptions(environment: Environment): void {
        this.data.dataTypeOptions = DATA_TYPE_CONFIG.getDataTypes(environment.availableDatasets);

        const currentDataset = this.data.feedForm.get('dataset')?.value;
        const isAvailable = this.data.dataTypeOptions.some(
            (opt) => opt.value === currentDataset
        );

        if (!isAvailable) {
            this.data.feedForm.patchValue({
                dataset: this.data.dataTypeOptions[0]?.value ?? null,
            });
        }
    }
}
