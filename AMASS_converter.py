import numpy as np
import json
import os
import argparse
from pathlib import Path

# Base output directory - all files will be saved here
BASE_OUTPUT_DIR = Path("Assets/Animations")

def convert_amass_to_json(npz_path, output_path, verbose=True):
    """
    Convert AMASS .npz file to JSON format for Unity.
    
    Args:
        npz_path: Path to the .npz file from AMASS dataset
        output_path: Path where the JSON file will be saved
        verbose: Print detailed information
    """
    try:
        # Load the NPZ file
        data = np.load(npz_path)
        
        if verbose:
            print(f"\nProcessing: {npz_path}")
            print(f"Available keys: {list(data.keys())}")
        
        # Check if this file has the required pose data
        if 'poses' not in data:
            print(f"⚠ Skipping: File does not contain 'poses' data (might be Stage I/marker data)")
            print(f"  This file has: {list(data.keys())}")
            print(f"  You need files with 'poses' and 'trans' keys")
            return False
        
        if 'trans' not in data:
            print(f"⚠ Skipping: File does not contain 'trans' data")
            return False
        
        # Extract key motion parameters
        motion_data = {
            'fps': float(data['mocap_framerate']) if 'mocap_framerate' in data else 60.0,
            'num_frames': int(data['poses'].shape[0]),
            
            # Body pose: 63 values (21 joints × 3 for axis-angle rotation)
            # SMPL+H body pose is compatible with SMPL-X body pose
            'poses': data['poses'][:, :63].tolist(),
            
            # Global orientation (root rotation): 3 values
            'global_orient': data['poses'][:, :3].tolist(),
            
            # Body pose (without root): 60 values (20 joints × 3)
            'body_pose': data['poses'][:, 3:66].tolist(),
            
            # Hand poses (if available): 90 values (30 joints × 3 per hand)
            'left_hand_pose': data['poses'][:, 66:111].tolist() if data['poses'].shape[1] > 66 else None,
            'right_hand_pose': data['poses'][:, 111:156].tolist() if data['poses'].shape[1] > 111 else None,
            
            # Root translation (global position)
            'trans': data['trans'].tolist(),
            
            # Shape parameters (body shape): 10-16 values
            'betas': data['betas'].tolist() if 'betas' in data else None,
            
            # Gender (if available)
            'gender': str(data['gender']) if 'gender' in data else 'neutral'
        }
        
        # Add metadata
        motion_data['metadata'] = {
            'source_file': os.path.basename(npz_path),
            'model_type': 'SMPL+H',
            'target_model': 'SMPL-X',
            'pose_body_shape': list(data['poses'].shape),
            'note': 'Body pose is directly compatible. Hands included if available.'
        }
        
        # Save as JSON
        with open(output_path, 'w') as f:
            json.dump(motion_data, f, indent=2)
        
        if verbose:
            print(f"✓ Converted successfully!")
            print(f"  Output: {output_path}")
            print(f"  Frames: {motion_data['num_frames']}")
            print(f"  FPS: {motion_data['fps']}")
            print(f"  Gender: {motion_data['gender']}")
            print(f"  Has hands: {motion_data['left_hand_pose'] is not None}")
        
        return True
        
    except Exception as e:
        print(f"✗ Error: {e}")
        return None  # None indicates error, False indicates skip

def batch_convert_amass_directory(input_dir, verbose=True):
    """
    Convert all .npz files in a directory to JSON.
    Files are saved to Assets/Animations/ preserving the full input directory structure.
    
    Args:
        input_dir: Directory containing AMASS .npz files
        verbose: Print detailed information
    """
    input_path = Path(input_dir)
    
    if not input_path.exists():
        print(f"Error: Input directory does not exist: {input_dir}")
        return
    
    npz_files = list(input_path.rglob('*.npz'))
    
    if len(npz_files) == 0:
        print(f"No .npz files found in {input_dir}")
        return
    
    print(f"\nFound {len(npz_files)} .npz files")
    print(f"Output base directory: {BASE_OUTPUT_DIR}\n")
    print("-" * 60)
    
    success_count = 0
    skip_count = 0
    error_count = 0
    
    for i, npz_file in enumerate(npz_files, 1):
        # Preserve full directory structure in output
        # Convert input path to output path: input.npz -> Assets/Animations/input.json
        output_file = BASE_OUTPUT_DIR / npz_file.with_suffix('.json')
        output_file.parent.mkdir(parents=True, exist_ok=True)
        
        print(f"\n[{i}/{len(npz_files)}]", end=" ")
        
        result = convert_amass_to_json(str(npz_file), str(output_file), verbose=verbose)
        if result is True:
            success_count += 1
        elif result is False:
            skip_count += 1
        else:  # None
            error_count += 1
    
    print("\n" + "=" * 60)
    print(f"Conversion complete:")
    print(f"  ✓ Successful: {success_count}")
    print(f"  ⚠ Skipped: {skip_count}")
    print(f"  ✗ Errors: {error_count}")
    print(f"  Total: {len(npz_files)}")

def main():
    parser = argparse.ArgumentParser(
        description='Convert AMASS .npz files to JSON format for Unity SMPL-X animation.\nOutput is automatically saved to Assets/Animations/ preserving directory structure.',
        formatter_class=argparse.RawDescriptionHelpFormatter,
        epilog="""
Examples:
  # Convert a single file
  python convert_amass.py AMASS/ACCAD/Female1General_c3d/A1_-_Stand_stageii.npz
  Output: Assets/Animations/AMASS/ACCAD/Female1General_c3d/A1_-_Stand_stageii.json
  
  # Convert entire directory
  python convert_amass.py AMASS/CMU
  Output: Assets/Animations/AMASS/CMU/.../*.json
  
  # Batch convert with less verbose output
  python convert_amass.py AMASS/ACCAD --quiet
        """
    )
    
    parser.add_argument(
        'input',
        help='Input .npz file or directory containing .npz files'
    )
    
    parser.add_argument(
        '-q', '--quiet',
        action='store_true',
        help='Reduce output verbosity (only show summary)'
    )
    
    args = parser.parse_args()
    
    input_path = Path(args.input)
    verbose = not args.quiet
    
    # Check if input exists
    if not input_path.exists():
        print(f"Error: Input path does not exist: {args.input}")
        return
    
    # Determine if single file or directory
    if input_path.is_file():
        # Single file conversion
        if input_path.suffix != '.npz':
            print(f"Error: Input file must be .npz format, got: {input_path.suffix}")
            return
        
        # Construct output path: Assets/Animations/{input_path}.json
        output_path = BASE_OUTPUT_DIR / input_path.with_suffix('.json')
        
        # Create output directory if needed
        output_path.parent.mkdir(parents=True, exist_ok=True)
        
        print("=" * 60)
        print("AMASS to JSON Converter - Single File Mode")
        print("=" * 60)
        print(f"Output will be saved to: {output_path}")
        
        convert_amass_to_json(str(input_path), str(output_path), verbose=verbose)
        
    elif input_path.is_dir():
        # Batch directory conversion
        print("=" * 60)
        print("AMASS to JSON Converter - Batch Mode")
        print("=" * 60)
        
        batch_convert_amass_directory(str(input_path), verbose=verbose)
        
    else:
        print(f"Error: Invalid input path: {args.input}")

if __name__ == "__main__":
    main()