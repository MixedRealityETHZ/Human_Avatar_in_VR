import numpy as np
import json
import os
import sys

def convert_npz_to_json(npz_path, output_path):
    """
    Convert AMASS .npz file to JSON format for Unity
    """
    # Load the .npz file
    data = np.load(npz_path)
    
    # Extract key parameters
    poses = data['poses']  # Body poses [frames, 156] for SMPL+H
    trans = data['trans']  # Global translation [frames, 3]
    
    # Optional: shape parameters (same for all frames)
    betas = data['betas'] if 'betas' in data else np.zeros(10)
    
    # Get frame count
    num_frames = poses.shape[0]
    frame_rate = float(data['mocap_framerate']) if 'mocap_framerate' in data else 30.0
    
    # Convert to lists for JSON serialization
    animation_data = {
        'num_frames': int(num_frames),
        'frame_rate': float(frame_rate),
        'betas': betas.tolist(),
        'frames': []
    }
    
    # Process each frame
    for i in range(num_frames):
        frame_data = {
            'frame_id': i,
            'poses': poses[i].tolist(),
            'trans': trans[i].tolist()
        }
        animation_data['frames'].append(frame_data)
    
    # Save as JSON
    with open(output_path, 'w') as f:
        json.dump(animation_data, f)
    
    print(f"Converted {npz_path} -> {output_path}")
    print(f"Frames: {num_frames}, Frame rate: {frame_rate}")

if __name__ == "__main__":
    if len(sys.argv) < 2:
        print("Usage: python convert_amass.py <path_to_npz_file>")
        sys.exit(1)
    
    npz_file = sys.argv[1]
    json_file = npz_file.replace('.npz', '.json')
    
    convert_npz_to_json(npz_file, json_file)